using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Dashboard.Common;

public sealed class AnalyticsOptionsValidator : IValidateOptions<AnalyticsOptions>
{
    public ValidateOptionsResult Validate(string? name, AnalyticsOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TimeZone))
            return ValidateOptionsResult.Fail("Analytics:TimeZone is required.");

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZone);
        }
        catch (TimeZoneNotFoundException)
        {
            return ValidateOptionsResult.Fail(
                $"Analytics:TimeZone '{options.TimeZone}' is not a valid IANA time zone.");
        }
        catch (InvalidTimeZoneException)
        {
            return ValidateOptionsResult.Fail(
                $"Analytics:TimeZone '{options.TimeZone}' is not a valid time zone.");
        }

        return ValidateOptionsResult.Success;
    }
}
