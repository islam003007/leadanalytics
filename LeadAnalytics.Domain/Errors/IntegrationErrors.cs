using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Domain.Errors;

public static class IntegrationErrors
{
    public const string NotConfiguredCode = "Integrations.Bitrix24.NotConfigured";
    public const string InvalidWebhookTokenCode = "Integrations.Bitrix24.InvalidWebhookToken";
    public const string InvalidWebhookPayloadCode = "Integrations.Bitrix24.InvalidWebhookPayload";
    public const string UnsupportedEventCode = "Integrations.Bitrix24.UnsupportedEvent";
    public const string BitrixApiErrorCode = "Integrations.Bitrix24.BitrixApiError";
    public const string SyncAlreadyRunningCode = "Integrations.Bitrix24.SyncAlreadyRunning";
    public const string SyncFailedCode = "Integrations.Bitrix24.SyncFailed";
    public const string InvalidApiKeyCode = "Integrations.Bitrix24.InvalidApiKey";
    public const string InvalidApiVersionCode = "Integrations.Bitrix24.InvalidApiVersion";

    public static Error NotConfigured() =>
        Error.Problem(NotConfiguredCode, "Bitrix24 integration is not configured.");

    public static Error InvalidWebhookToken() =>
        Error.Forbidden(InvalidWebhookTokenCode, "The Bitrix24 webhook token is invalid.");

    public static Error InvalidWebhookPayload() =>
        Error.Problem(InvalidWebhookPayloadCode, "The Bitrix24 webhook payload is invalid.");

    public static Error UnsupportedEvent(string eventName) =>
        Error.Problem(UnsupportedEventCode, $"The Bitrix24 event '{eventName}' is not supported.");

    public static Error BitrixApiError(string code, string description) =>
        Error.Problem(BitrixApiErrorCode, $"Bitrix24 API error '{code}': {description}");

    public static Error SyncAlreadyRunning() =>
        Error.Conflict(SyncAlreadyRunningCode, "A Bitrix24 synchronization is already running.");

    public static Error SyncFailed(string description) =>
        Error.Problem(SyncFailedCode, $"Bitrix24 synchronization failed: {description}");

    public static Error InvalidApiKey() =>
        Error.Forbidden(InvalidApiKeyCode, "The integration API key is invalid.");

    public static Error InvalidApiVersion(string version) =>
        Error.Problem(InvalidApiVersionCode, $"The Bitrix24 API version '{version}' is not supported.");
}
