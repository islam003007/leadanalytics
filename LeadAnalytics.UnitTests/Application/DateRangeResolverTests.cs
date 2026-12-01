using LeadAnalytics.Application.Features.Dashboard.Common;

namespace LeadAnalytics.UnitTests.Application;

public class DateRangeResolverTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Today_ReturnsCurrentDayAndPreviousDayComparison()
    {
        var range = DateRangeResolver.Resolve(
            DashboardPeriod.Today,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        range.FromLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        range.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        range.FromUtc.Should().Be(new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
        range.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        range.PreviousFromUtc.Should().Be(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc));
        range.PreviousToUtc.Should().Be(new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Last30Days_ReturnsInclusiveThirtyDayWindow()
    {
        var range = DateRangeResolver.Resolve(
            DashboardPeriod.Last30Days,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        range.FromLocalDate.Should().Be(new DateOnly(2026, 11, 1));
        range.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        range.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void LastMonth_ReturnsPreviousCalendarMonth()
    {
        var range = DateRangeResolver.Resolve(
            DashboardPeriod.LastMonth,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        range.FromLocalDate.Should().Be(new DateOnly(2026, 10, 1));
        range.ToLocalDate.Should().Be(new DateOnly(2026, 10, 31));
        range.FromUtc.Should().Be(new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));
        range.ToUtc.Should().Be(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Last7Days_ReturnsInclusiveSevenDayWindow()
    {
        var range = DateRangeResolver.Resolve(
            DashboardPeriod.Last7Days,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        range.FromLocalDate.Should().Be(new DateOnly(2026, 11, 24));
        range.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        range.FromUtc.Should().Be(new DateTime(2026, 11, 24, 0, 0, 0, DateTimeKind.Utc));
        range.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void ThisMonth_ReturnsCalendarMonth()
    {
        var range = DateRangeResolver.Resolve(
            DashboardPeriod.ThisMonth,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        range.FromLocalDate.Should().Be(new DateOnly(2026, 11, 1));
        range.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        range.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Custom_ReturnsInclusiveRangeAndPreviousWindow()
    {
        var from = new DateOnly(2026, 11, 1);
        var to = new DateOnly(2026, 11, 30);

        var range = DateRangeResolver.Resolve(
            DashboardPeriod.Custom,
            from,
            to,
            TimeZoneInfo.Utc,
            Now);

        range.FromLocalDate.Should().Be(from);
        range.ToLocalDate.Should().Be(to);
        range.FromUtc.Should().Be(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
        range.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        range.PreviousFromUtc.Should().Be(new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc));
        range.PreviousToUtc.Should().Be(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
    }
}
