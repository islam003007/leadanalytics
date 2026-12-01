namespace LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

public record BitrixWebhookEvent(
    BitrixWebhookEventType Type,
    long BitrixId,
    string? ApplicationToken);
