using LeadAnalytics.Application.Features.Dashboard.Common;
using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.UnitTests.Application;

public class DateRangeResolverTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Today_ReturnsCurrentDayAndPreviousDayComparison()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.Today,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.FromLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        result.Value.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        result.Value.FromUtc.Should().Be(new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
        result.Value.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        result.Value.PreviousFromUtc.Should().Be(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc));
        result.Value.PreviousToUtc.Should().Be(new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Last30Days_ReturnsInclusiveThirtyDayWindow()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.Last30Days,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.FromLocalDate.Should().Be(new DateOnly(2026, 11, 1));
        result.Value.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        result.Value.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void LastMonth_ReturnsPreviousCalendarMonth()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.LastMonth,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.FromLocalDate.Should().Be(new DateOnly(2026, 10, 1));
        result.Value.ToLocalDate.Should().Be(new DateOnly(2026, 10, 31));
        result.Value.FromUtc.Should().Be(new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));
        result.Value.ToUtc.Should().Be(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Last7Days_ReturnsInclusiveSevenDayWindow()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.Last7Days,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.FromLocalDate.Should().Be(new DateOnly(2026, 11, 24));
        result.Value.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        result.Value.FromUtc.Should().Be(new DateTime(2026, 11, 24, 0, 0, 0, DateTimeKind.Utc));
        result.Value.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void ThisMonth_ReturnsCalendarMonth()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.ThisMonth,
            null,
            null,
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.FromLocalDate.Should().Be(new DateOnly(2026, 11, 1));
        result.Value.ToLocalDate.Should().Be(new DateOnly(2026, 11, 30));
        result.Value.ToUtc.Should().Be(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Custom_RejectsMissingBounds()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.Custom,
            null,
            new DateOnly(2026, 11, 30),
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Dashboard.InvalidCustomRange");
    }

    [Fact]
    public void Custom_RejectsRangesOverTwoYears()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.Custom,
            new DateOnly(2024, 1, 1),
            new DateOnly(2026, 11, 30),
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Dashboard.RangeTooLarge");
    }

    [Fact]
    public void Custom_RejectsReversedBounds()
    {
        var result = DateRangeResolver.Resolve(
            DashboardPeriod.Custom,
            new DateOnly(2026, 11, 30),
            new DateOnly(2026, 11, 1),
            TimeZoneInfo.Utc,
            Now);

        result.IsSuccess.Should().BeFalse();
        result.Error.Type.Should().Be(ErrorType.Problem);
    }
}
