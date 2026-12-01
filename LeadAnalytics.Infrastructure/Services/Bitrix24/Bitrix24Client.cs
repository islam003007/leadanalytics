using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using Microsoft.Extensions.Logging;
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

    private static readonly string[] V2SelectFields =
    [
        "ID", "TITLE", "NAME", "LAST_NAME", "STATUS_ID", "SOURCE_ID", "ASSIGNED_BY_ID",
        "DATE_CREATE", "DATE_MODIFY", "PHONE", "EMAIL"
    ];

    private static readonly SemaphoreSlim ReferenceLock = new(1, 1);
    private static BitrixReferenceData? _referenceData;
    private static DateTimeOffset _referenceDataExpiresAt;

    private readonly HttpClient _httpClient;
    private readonly IOptions<Bitrix24Options> _options;
    private readonly Bitrix24RateLimiter _rateLimiter;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<Bitrix24Client> _logger;

    public Bitrix24Client(
        HttpClient httpClient,
        IOptions<Bitrix24Options> options,
        Bitrix24RateLimiter rateLimiter,
        TimeProvider timeProvider,
        ILogger<Bitrix24Client> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _rateLimiter = rateLimiter;
        _timeProvider = timeProvider;
        _logger = logger;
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
        var apiVersion = _options.Value.ApiVersion;

        if (apiVersion == BitrixApiVersion.V3)
        {
            var envelope = document.RootElement.Deserialize<BitrixV3ListEnvelope>(JsonOptions);

            if (envelope?.Result is null)
                return Result.Failure<BitrixLeadPage>(
                    IntegrationErrors.BitrixApiError("INVALID_RESPONSE", "Bitrix24 returned no result items."));

            var items = envelope.Result.Items ?? [];
            var leads = items.Select(MapV3).ToList();

            return new BitrixLeadPage(leads, items.Count >= query.PageSize);
        }
        else
        {
            var envelope = document.RootElement.Deserialize<BitrixV2ListEnvelope>(JsonOptions);

            if (envelope?.Result is null)
                return Result.Failure<BitrixLeadPage>(
                    IntegrationErrors.BitrixApiError("INVALID_RESPONSE", "Bitrix24 returned no result items."));

            var referenceData = await GetReferenceDataAsync(cancellationToken);
            var leads = envelope.Result.Select(x => MapV2(x, referenceData)).ToList();
            return new BitrixLeadPage(leads, envelope.Next is > 0);
        }
    }

    public async Task<Result<BitrixLead>> GetLeadAsync(long bitrixId, CancellationToken cancellationToken)
    {
        if (!_options.Value.IsConfigured)
            return Result.Failure<BitrixLead>(IntegrationErrors.NotConfigured());

        var body = _options.Value.ApiVersion == BitrixApiVersion.V3
            ? new Dictionary<string, object?>
            {
                ["id"] = bitrixId,
                ["select"] = V3SelectFields
            }
            : new Dictionary<string, object?>
            {
                ["ID"] = bitrixId
            };

        var response = await SendAsync("crm.lead.get", body, cancellationToken);

        if (!response.IsSuccess)
        {
            if (response.Error.Code == IntegrationErrors.BitrixApiErrorCode &&
                response.Error.Description.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId));
            }

            if (response.Error.Code == IntegrationErrors.BitrixApiErrorCode &&
                response.Error.Description.Contains("404", StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId));
            }

            return Result.Failure<BitrixLead>(response.Error);
        }

        using var document = response.Value;

        if (_options.Value.ApiVersion == BitrixApiVersion.V3)
        {
            var envelope = document.RootElement.Deserialize<BitrixV3GetEnvelope>(JsonOptions);

            if (envelope?.Result?.Item is null)
                return Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId));

            return MapV3(envelope.Result.Item);
        }

        var v2Envelope = document.RootElement.Deserialize<BitrixV2GetEnvelope>(JsonOptions);

        if (v2Envelope?.Result is null)
            return Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId));

        var referenceData = await GetReferenceDataAsync(cancellationToken);
        return MapV2(v2Envelope.Result, referenceData);
    }

    private Dictionary<string, object?> BuildListBody(BitrixLeadQuery query)
    {
        if (_options.Value.ApiVersion == BitrixApiVersion.V3)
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

        var v2Body = new Dictionary<string, object?>
        {
            ["select"] = V2SelectFields,
            ["order"] = new Dictionary<string, string> { ["DATE_MODIFY"] = "ASC" },
            ["start"] = (query.Page - 1) * query.PageSize
        };

        if (query.ModifiedSinceUtc is not null)
        {
            v2Body["filter"] = new Dictionary<string, string>
            {
                [">DATE_MODIFY"] = FormatBitrixDate(query.ModifiedSinceUtc.Value)
            };
        }

        return v2Body;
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

        if (_options.Value.ApiVersion == BitrixApiVersion.V2)
            return baseUrl + method;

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

        var assignedName = JoinName(lead.AssignedBy?.FirstName, lead.AssignedBy?.LastName);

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
            assignedName,
            createdAt,
            updatedAt);
    }

    private BitrixLead MapV2(BitrixV2Lead lead, BitrixReferenceData referenceData)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var createdAt = ParseDate(lead.DateCreate) ?? now;
        var updatedAt = ParseDate(lead.DateModify) ?? createdAt;

        var phone = lead.Phone?
            .Select(x => x.Value)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        var email = lead.Email?
            .Select(x => x.Value)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        _ = long.TryParse(lead.AssignedById, NumberStyles.Integer, CultureInfo.InvariantCulture, out var assignedToId);
        var assignedToIdValue = assignedToId == 0 ? (long?)null : assignedToId;

        return new BitrixLead(
            lead.Id,
            BuildTitle(lead.Title, lead.Name, lead.LastName, lead.Id),
            lead.Name,
            lead.LastName,
            phone,
            email,
            lead.SourceId,
            Lookup(referenceData.Sources, lead.SourceId),
            lead.StatusId,
            Lookup(referenceData.Statuses, lead.StatusId),
            assignedToIdValue,
            Lookup(referenceData.Users, assignedToIdValue),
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

    private async Task<BitrixReferenceData> GetReferenceDataAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var cached = _referenceData;

        if (cached is not null && now < _referenceDataExpiresAt)
            return cached;

        await ReferenceLock.WaitAsync(cancellationToken);

        try
        {
            now = _timeProvider.GetUtcNow();
            cached = _referenceData;

            if (cached is not null && now < _referenceDataExpiresAt)
                return cached;

            var statuses = await LoadStatusLookupAsync("STATUS", cancellationToken);
            var sources = await LoadStatusLookupAsync("SOURCE", cancellationToken);
            var users = await LoadUserLookupAsync(cancellationToken);

            var referenceData = new BitrixReferenceData(statuses, sources, users);
            _referenceData = referenceData;
            _referenceDataExpiresAt = now.AddMinutes(10);

            return referenceData;
        }
        finally
        {
            ReferenceLock.Release();
        }
    }

    private async Task<IReadOnlyDictionary<string, string>> LoadStatusLookupAsync(
        string entityId,
        CancellationToken cancellationToken)
    {
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var response = await SendAsync(
            "crm.status.list",
            new Dictionary<string, object?>
            {
                ["filter"] = new Dictionary<string, object?> { ["ENTITY_ID"] = entityId }
            },
            cancellationToken);

        if (!response.IsSuccess)
        {
            _logger.LogWarning(
                "Could not load Bitrix24 {EntityId} reference data: {Error}",
                entityId,
                response.Error.Description);
            return lookup;
        }

        using var document = response.Value;

        if (!document.RootElement.TryGetProperty("result", out var result)
            || result.ValueKind != JsonValueKind.Array)
        {
            return lookup;
        }

        foreach (var item in result.EnumerateArray())
        {
            var id = GetString(item, "STATUS_ID");
            var name = GetString(item, "NAME");

            if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name))
                lookup[id] = name;
        }

        return lookup;
    }

    private async Task<IReadOnlyDictionary<long, string>> LoadUserLookupAsync(
        CancellationToken cancellationToken)
    {
        var lookup = new Dictionary<long, string>();
        var response = await SendAsync(
            "user.get",
            new Dictionary<string, object?>
            {
                ["filter"] = new Dictionary<string, object?> { ["ACTIVE"] = true }
            },
            cancellationToken);

        if (!response.IsSuccess)
        {
            _logger.LogWarning(
                "Could not load Bitrix24 users for assignee names: {Error}",
                response.Error.Description);
            return lookup;
        }

        using var document = response.Value;

        if (!document.RootElement.TryGetProperty("result", out var result)
            || result.ValueKind != JsonValueKind.Array)
        {
            return lookup;
        }

        foreach (var item in result.EnumerateArray())
        {
            var idValue = GetString(item, "ID");
            var name = JoinName(GetString(item, "NAME"), GetString(item, "LAST_NAME"));

            if (long.TryParse(idValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                && !string.IsNullOrWhiteSpace(name))
            {
                lookup[id] = name;
            }
        }

        return lookup;
    }

    private static string? GetString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property)
            && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static string? Lookup(IReadOnlyDictionary<string, string> lookup, string? key) =>
        key is not null && lookup.TryGetValue(key, out var value) ? value : null;

    private static string? Lookup(IReadOnlyDictionary<long, string> lookup, long? key) =>
        key is not null && lookup.TryGetValue(key.Value, out var value) ? value : null;

    private sealed record BitrixReferenceData(
        IReadOnlyDictionary<string, string> Statuses,
        IReadOnlyDictionary<string, string> Sources,
        IReadOnlyDictionary<long, string> Users);
}
