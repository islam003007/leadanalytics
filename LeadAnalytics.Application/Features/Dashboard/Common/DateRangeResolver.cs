namespace LeadAnalytics.Application.Features.Dashboard.Common;

public static class DateRangeResolver
{
    public const int MaxCustomRangeDays = 731;

    public static DateRange Resolve(
        DashboardPeriod period,
        DateOnly? from,
        DateOnly? to,
        TimeZoneInfo timeZone,
        DateTime nowUtc)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone));

        DateOnly fromDate;
        DateOnly toDateExclusive;
        DateOnly previousFromDate;
        DateOnly previousToDate;

        switch (period)
        {
            case DashboardPeriod.Today:
                fromDate = today;
                toDateExclusive = today.AddDays(1);
                previousFromDate = today.AddDays(-1);
                previousToDate = today;
                break;

            case DashboardPeriod.Last7Days:
                fromDate = today.AddDays(-6);
                toDateExclusive = today.AddDays(1);
                previousFromDate = fromDate.AddDays(-7);
                previousToDate = fromDate;
                break;

            case DashboardPeriod.Last30Days:
                fromDate = today.AddDays(-29);
                toDateExclusive = today.AddDays(1);
                previousFromDate = fromDate.AddDays(-30);
                previousToDate = fromDate;
                break;

            case DashboardPeriod.ThisMonth:
                {
                    fromDate = new DateOnly(today.Year, today.Month, 1);
                    toDateExclusive = fromDate.AddMonths(1);
                    previousFromDate = fromDate.AddMonths(-1);
                    previousToDate = fromDate;
                    break;
                }

            case DashboardPeriod.LastMonth:
                {
                    var firstOfCurrentMonth = new DateOnly(today.Year, today.Month, 1);
                    fromDate = firstOfCurrentMonth.AddMonths(-1);
                    toDateExclusive = firstOfCurrentMonth;
                    previousFromDate = firstOfCurrentMonth.AddMonths(-2);
                    previousToDate = firstOfCurrentMonth.AddMonths(-1);
                    break;
                }

            case DashboardPeriod.Custom:
                {
                    fromDate = from!.Value;
                    toDateExclusive = to!.Value.AddDays(1);
                    previousFromDate = fromDate.AddDays(-(to.Value.DayNumber - fromDate.DayNumber + 1));
                    previousToDate = fromDate;
                    break;
                }

            default:
                throw new ArgumentOutOfRangeException(nameof(period), period, "Unsupported dashboard period.");
        }

        return new DateRange(
            ToUtcStart(fromDate, timeZone),
            ToUtcStart(toDateExclusive, timeZone),
            fromDate,
            toDateExclusive.AddDays(-1),
            ToUtcStart(previousFromDate, timeZone),
            ToUtcStart(previousToDate, timeZone));
    }

    private static DateTime ToUtcStart(DateOnly date, TimeZoneInfo timeZone)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var offset = timeZone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).UtcDateTime;
    }
}
