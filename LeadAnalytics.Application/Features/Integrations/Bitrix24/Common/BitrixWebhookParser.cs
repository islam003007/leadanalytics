using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

public static class BitrixWebhookParser
{
    public static Result<BitrixWebhookEvent> Parse(IReadOnlyDictionary<string, string?> payload)
    {
        if (!payload.TryGetValue("event", out var eventName) || string.IsNullOrWhiteSpace(eventName))
            return Result.Failure<BitrixWebhookEvent>(IntegrationErrors.InvalidWebhookPayload());

        var idValue = GetValue(payload, "data[FIELDS][ID]")
            ?? GetValue(payload, "data[ID]");

        if (!long.TryParse(idValue, out var bitrixId) || bitrixId <= 0)
            return Result.Failure<BitrixWebhookEvent>(IntegrationErrors.InvalidWebhookPayload());

        var eventType = eventName switch
        {
            "ONCRMLEADADD" => BitrixWebhookEventType.LeadAdded,
            "ONCRMLEADUPDATE" => BitrixWebhookEventType.LeadUpdated,
            "ONCRMLEADDELETE" => BitrixWebhookEventType.LeadDeleted,
            _ => (BitrixWebhookEventType?)null
        };

        if (eventType is null)
            return Result.Failure<BitrixWebhookEvent>(IntegrationErrors.UnsupportedEvent(eventName));

        return new BitrixWebhookEvent(
            eventType.Value,
            bitrixId,
            GetValue(payload, "auth[application_token]"));
    }

    private static string? GetValue(IReadOnlyDictionary<string, string?> payload, string key) =>
        payload.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
}
