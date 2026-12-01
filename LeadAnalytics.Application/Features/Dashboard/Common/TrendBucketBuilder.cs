using System.Globalization;

namespace LeadAnalytics.Application.Features.Dashboard.Common;

public static class TrendBucketBuilder
{
    public static IReadOnlyList<TrendPoint> Build(
        IReadOnlyList<DateTime> createdAtsUtc,
        DateRange range,
        TrendGranularity granularity,
        TimeZoneInfo timeZone)
    {
        var counts = new Dictionary<DateTime, int>();

        foreach (var timestamp in createdAtsUtc)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(timestamp, timeZone);
            var bucket = BucketStart(local, granularity);
            counts[bucket] = counts.GetValueOrDefault(bucket) + 1;
        }

        var start = BucketStart(TimeZoneInfo.ConvertTimeFromUtc(range.FromUtc, timeZone), granularity);
        var end = TimeZoneInfo.ConvertTimeFromUtc(range.ToUtc, timeZone);
        var points = new List<TrendPoint>();

        for (var cursor = start; cursor < end; cursor = Next(cursor, granularity))
        {
            var offset = timeZone.GetUtcOffset(cursor);
            var bucketStartUtc = new DateTimeOffset(cursor, offset).UtcDateTime;

            points.Add(new TrendPoint(
                bucketStartUtc,
                FormatLabel(cursor, granularity),
                counts.GetValueOrDefault(cursor)));
        }

        return points;
    }

    public static TrendGranularity ResolveGranularity(DateRange range, DashboardPeriod period)
    {
        if (period == DashboardPeriod.Today)
            return TrendGranularity.Hour;

        var days = range.ToLocalDate.DayNumber - range.FromLocalDate.DayNumber + 1;

        if (days <= 31)
            return TrendGranularity.Day;

        if (days <= 180)
            return TrendGranularity.Week;

        return TrendGranularity.Month;
    }

    private static DateTime BucketStart(DateTime local, TrendGranularity granularity) =>
        granularity switch
        {
            TrendGranularity.Hour => new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0, DateTimeKind.Unspecified),
            TrendGranularity.Week => StartOfWeek(local.Date),
            TrendGranularity.Month => new DateTime(local.Year, local.Month, 1, 0, 0, 0, DateTimeKind.Unspecified),
            _ => local.Date
        };

    private static DateTime Next(DateTime cursor, TrendGranularity granularity) =>
        granularity switch
        {
            TrendGranularity.Hour => cursor.AddHours(1),
            TrendGranularity.Week => cursor.AddDays(7),
            TrendGranularity.Month => cursor.AddMonths(1),
            _ => cursor.AddDays(1)
        };

    private static DateTime StartOfWeek(DateTime date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7; // Monday = 0
        return date.AddDays(-diff);
    }

    private static string FormatLabel(DateTime local, TrendGranularity granularity) =>
        granularity switch
        {
            TrendGranularity.Hour => local.ToString("HH:00", CultureInfo.InvariantCulture),
            TrendGranularity.Month => local.ToString("MMM yyyy", CultureInfo.InvariantCulture),
            _ => local.ToString("MMM d", CultureInfo.InvariantCulture)
        };
}
