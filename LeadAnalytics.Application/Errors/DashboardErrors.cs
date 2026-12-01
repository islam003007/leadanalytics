using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Errors;

public static class DashboardErrors
{
    public const string InvalidPeriodCode = "Dashboard.InvalidPeriod";
    public const string InvalidCustomRangeCode = "Dashboard.InvalidCustomRange";
    public const string RangeTooLargeCode = "Dashboard.RangeTooLarge";
    public const string InvalidTimeZoneCode = "Dashboard.InvalidTimeZone";

    public static Error InvalidPeriod(string period) =>
        Error.Problem(InvalidPeriodCode, $"The dashboard period '{period}' is not supported.");

    public static Error InvalidCustomRange() =>
        Error.Problem(InvalidCustomRangeCode, "A custom period requires both From and To, and From must not be after To.");

    public static Error RangeTooLarge(int maxDays) =>
        Error.Problem(RangeTooLargeCode, $"The selected range must not exceed {maxDays} days.");
}
