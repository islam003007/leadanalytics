using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

public sealed class Bitrix24OptionsValidator : IValidateOptions<Bitrix24Options>
{
    public ValidateOptionsResult Validate(string? name, Bitrix24Options options)
    {
        if (!options.Enabled)
            return ValidateOptionsResult.Success;

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.WebhookUrl))
        {
            failures.Add("Bitrix24:WebhookUrl is required when Bitrix24:Enabled is true.");
        }
        else if (!Uri.TryCreate(options.WebhookUrl, UriKind.Absolute, out var webhookUri)
                 || webhookUri.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add("Bitrix24:WebhookUrl must be an absolute HTTPS URL.");
        }

        if (!string.IsNullOrWhiteSpace(options.PortalUrl)
            && (!Uri.TryCreate(options.PortalUrl, UriKind.Absolute, out var portalUri)
                || portalUri.Scheme != Uri.UriSchemeHttps))
        {
            failures.Add("Bitrix24:PortalUrl must be an absolute HTTPS URL when provided.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
