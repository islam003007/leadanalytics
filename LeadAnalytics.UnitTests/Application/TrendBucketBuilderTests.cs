using LeadAnalytics.Application.Features.Dashboard.Common;

namespace LeadAnalytics.UnitTests.Application;

public class TrendBucketBuilderTests
{
    [Fact]
    public void Build_DailyBuckets_IncludeZeroCounts()
    {
        var range = new DateRange(
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 3),
            DashboardPeriod.Custom,
            new DateTime(2026, 10, 29, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));

        var timestamps = new[]
        {
            new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 1, 15, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc)
        };

        var points = TrendBucketBuilder.Build(timestamps, range, TrendGranularity.Day, TimeZoneInfo.Utc);

        points.Should().HaveCount(3);
        points[0].Count.Should().Be(2);
        points[1].Count.Should().Be(0);
        points[2].Count.Should().Be(1);
    }

    [Fact]
    public void ResolveGranularity_UsesDailyForFullCalendarMonth()
    {
        var range = new DateRange(
            new DateTime(2026, 9, 30, 21, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 31, 22, 0, 0, DateTimeKind.Utc),
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 31),
            DashboardPeriod.LastMonth,
            new DateTime(2026, 8, 31, 21, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 9, 30, 21, 0, 0, DateTimeKind.Utc));

        TrendBucketBuilder.ResolveGranularity(range, DashboardPeriod.LastMonth)
            .Should().Be(TrendGranularity.Day);
    }

    [Fact]
    public void ResolveGranularity_UsesHourlyForToday()
    {
        var range = new DateRange(
            new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateOnly(2026, 11, 30),
            new DateOnly(2026, 11, 30),
            DashboardPeriod.Today,
            new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));

        TrendBucketBuilder.ResolveGranularity(range, DashboardPeriod.Today)
            .Should().Be(TrendGranularity.Hour);
    }
}
