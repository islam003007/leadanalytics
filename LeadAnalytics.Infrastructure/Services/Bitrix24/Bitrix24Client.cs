using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Infrastructure.Services.Bitrix24;

internal sealed class Bitrix24Client : IBitrix24Client
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private static readonly string[] V3SelectFields =
    [
        "id", "title", "name", "lastName", "stageId", "sourceId", "assignedById",
        "createdTime", "updatedTime", "phone", "email", "stage", "source", "assignedBy"
    ];

    private readonly HttpClient _httpClient;
    private readonly IOptions<Bitrix24Options> _options;
    private readonly Bitrix24RateLimiter _rateLimiter;
    private readonly TimeProvider _timeProvider;

    public Bitrix24Client(
        HttpClient httpClient,
        IOptions<Bitrix24Options> options,
        Bitrix24RateLimiter rateLimiter,
        TimeProvider timeProvider)
    {
        _httpClient = httpClient;
        _options = options;
        _rateLimiter = rateLimiter;
        _timeProvider = timeProvider;
    }

    public async Task<Result<BitrixLeadPage>> GetLeadsAsync(
        BitrixLeadQuery query,
        CancellationToken cancellationToken)
    {
        if (!_options.Value.IsConfigured)
            return Result.Failure<BitrixLeadPage>(IntegrationErrors.NotConfigured());

        var body = BuildListBody(query);
        var response = await SendAsync("crm.lead.list", body, cancellationToken);

        if (!response.IsSuccess)
            return Result.Failure<BitrixLeadPage>(response.Error);

        using var document = response.Value;
        var envelope = document.RootElement.Deserialize<BitrixV3ListEnvelope>(JsonOptions);

        if (envelope?.Result is null)
            return Result.Failure<BitrixLeadPage>(
                IntegrationErrors.BitrixApiError("INVALID_RESPONSE", "Bitrix24 returned no result items."));

        var items = envelope.Result.Items ?? [];
        return new BitrixLeadPage(items.Select(MapV3).ToList(), items.Count >= query.PageSize);
    }

    public async Task<Result<BitrixLead>> GetLeadAsync(long bitrixId, CancellationToken cancellationToken)
    {
        if (!_options.Value.IsConfigured)
            return Result.Failure<BitrixLead>(IntegrationErrors.NotConfigured());

        var body = new Dictionary<string, object?>
        {
            ["id"] = bitrixId,
            ["select"] = V3SelectFields
        };

        var response = await SendAsync("crm.lead.get", body, cancellationToken);

        if (!response.IsSuccess)
        {
            if (response.Error.Code == IntegrationErrors.BitrixApiErrorCode &&
                (response.Error.Description.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase)
                    || response.Error.Description.Contains("404", StringComparison.OrdinalIgnoreCase)))
            {
                return Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId));
            }

            return Result.Failure<BitrixLead>(response.Error);
        }

        using var document = response.Value;
        var envelope = document.RootElement.Deserialize<BitrixV3GetEnvelope>(JsonOptions);

        if (envelope?.Result?.Item is null)
            return Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId));

        return MapV3(envelope.Result.Item);
    }

    private static Dictionary<string, object?> BuildListBody(BitrixLeadQuery query)
    {
        var body = new Dictionary<string, object?>
        {
            ["select"] = V3SelectFields,
            ["order"] = new Dictionary<string, string> { ["updatedTime"] = "ASC" },
            ["pagination"] = new Dictionary<string, object>
            {
                ["limit"] = query.PageSize,
                ["page"] = query.Page
            }
        };

        if (query.ModifiedSinceUtc is not null)
        {
            body["filter"] = new object[]
            {
                new object[] { "updatedTime", ">", FormatBitrixDate(query.ModifiedSinceUtc.Value) }
            };
        }

        return body;
    }

    private async Task<Result<JsonDocument>> SendAsync(
        string method,
        object body,
        CancellationToken cancellationToken)
    {
        var url = BuildUrl(method);
        var json = JsonSerializer.Serialize(body, JsonOptions);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            await _rateLimiter.WaitAsync(cancellationToken);

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var content = await response.Content.ReadAsStringAsync(cancellationToken);

                if ((int)response.StatusCode is 429 or 503)
                {
                    await Task.Delay(GetRetryDelay(response, attempt), cancellationToken);
                    continue;
                }

                JsonDocument document;

                try
                {
                    document = JsonDocument.Parse(content);
                }
                catch (JsonException)
                {
                    return Result.Failure<JsonDocument>(
                        IntegrationErrors.BitrixApiError(
                            "INVALID_RESPONSE",
                            "Bitrix24 returned a non-JSON response."));
                }

                if (!response.IsSuccessStatusCode)
                {
                    var error = ReadError(document);
                    document.Dispose();

                    if (response.StatusCode == HttpStatusCode.NotFound)
                    {
                        return Result.Failure<JsonDocument>(
                            IntegrationErrors.BitrixApiError("NOT_FOUND", "The Bitrix24 entity was not found."));
                    }

                    return Result.Failure<JsonDocument>(
                        IntegrationErrors.BitrixApiError(
                            error?.Code ?? $"HTTP_{(int)response.StatusCode}",
                            error?.Description ?? response.ReasonPhrase ?? "Bitrix24 request failed."));
                }

                var apiError = ReadError(document);

                if (apiError is not null)
                {
                    document.Dispose();
                    return Result.Failure<JsonDocument>(
                        IntegrationErrors.BitrixApiError(apiError.Value.Code, apiError.Value.Description));
                }

                return document;
            }
            catch (HttpRequestException) when (attempt < 2)
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt + 1), cancellationToken);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && attempt < 2)
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt + 1), cancellationToken);
            }
        }

        return Result.Failure<JsonDocument>(
            IntegrationErrors.BitrixApiError("UNREACHABLE", "Bitrix24 did not respond successfully after retries."));
    }

    private string BuildUrl(string method)
    {
        var baseUrl = _options.Value.WebhookUrl.Trim();

        if (!baseUrl.EndsWith('/'))
            baseUrl += "/";

        var uri = new Uri(baseUrl);
        var path = uri.AbsolutePath;

        if (!path.Contains("/rest/api/", StringComparison.OrdinalIgnoreCase))
            path = path.Replace("/rest/", "/rest/api/", StringComparison.OrdinalIgnoreCase);

        var builder = new UriBuilder(uri)
        {
            Path = path.TrimEnd('/') + "/" + method
        };

        return builder.Uri.ToString();
    }

    private static TimeSpan GetRetryDelay(HttpResponseMessage response, int attempt)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta)
            return delta > TimeSpan.FromSeconds(10) ? TimeSpan.FromSeconds(10) : delta;

        return TimeSpan.FromSeconds(Math.Min(10, Math.Pow(2, attempt + 1)));
    }

    private static (string Code, string Description)? ReadError(JsonDocument document)
    {
        var root = document.RootElement;

        if (!root.TryGetProperty("error", out var error))
            return null;

        if (error.ValueKind == JsonValueKind.Object)
        {
            var code = error.TryGetProperty("code", out var codeElement)
                ? codeElement.GetString()
                : null;
            var message = error.TryGetProperty("message", out var messageElement)
                ? messageElement.GetString()
                : null;

            return (code ?? "BITRIX_ERROR", message ?? "Bitrix24 API error.");
        }

        if (error.ValueKind == JsonValueKind.String)
        {
            var code = error.GetString() ?? "BITRIX_ERROR";
            var description = root.TryGetProperty("error_description", out var descriptionElement)
                ? descriptionElement.GetString()
                : null;

            return (code, description ?? "Bitrix24 API error.");
        }

        return null;
    }

    private BitrixLead MapV3(BitrixV3Lead lead)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var createdAt = ParseDate(lead.CreatedTime) ?? now;
        var updatedAt = ParseDate(lead.UpdatedTime) ?? createdAt;

        var phone = lead.Phone?
            .Select(x => x.Value)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        var email = lead.Email?
            .Select(x => x.Value)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        return new BitrixLead(
            lead.Id,
            BuildTitle(lead.Title, lead.Name, lead.LastName, lead.Id),
            lead.Name,
            lead.LastName,
            phone,
            email,
            lead.SourceId,
            lead.Source?.Name,
            lead.StageId,
            lead.Stage?.Name,
            lead.AssignedById,
            JoinName(lead.AssignedBy?.FirstName, lead.AssignedBy?.LastName),
            createdAt,
            updatedAt);
    }

    private static string BuildTitle(string? title, string? firstName, string? lastName, long bitrixId)
    {
        if (!string.IsNullOrWhiteSpace(title))
            return title;

        var name = JoinName(firstName, lastName);
        return string.IsNullOrWhiteSpace(name) ? $"Lead #{bitrixId}" : name;
    }

    private static string? JoinName(string? firstName, string? lastName)
    {
        var parts = new[] { firstName, lastName }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();

        return parts.Length == 0 ? null : string.Join(' ', parts);
    }

    private static DateTime? ParseDate(string? value) =>
        DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var parsed)
            ? parsed.UtcDateTime
            : null;

    private static string FormatBitrixDate(DateTime value) =>
        value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
