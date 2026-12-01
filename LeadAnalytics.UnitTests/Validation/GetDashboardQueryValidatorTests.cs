using LeadAnalytics.Application.Features.Dashboard;
using LeadAnalytics.Application.Features.Dashboard.Common;

namespace LeadAnalytics.UnitTests.Validation;

public class GetDashboardQueryValidatorTests
{
    private readonly GetDashboardQueryValidator _validator = new();

    [Fact]
    public void CustomRange_PassesWhenBoundsAreValid()
    {
        var query = new GetDashboardQuery(
            DashboardPeriod.Custom,
            new DateOnly(2026, 11, 1),
            new DateOnly(2026, 11, 30));

        _validator.Validate(query).IsValid.Should().BeTrue();
    }

    [Fact]
    public void CustomRange_RequiresBothBounds()
    {
        var query = new GetDashboardQuery(
            DashboardPeriod.Custom,
            new DateOnly(2026, 11, 1),
            null);

        _validator.Validate(query).IsValid.Should().BeFalse();
    }

    [Fact]
    public void CustomRange_RejectsReversedBounds()
    {
        var query = new GetDashboardQuery(
            DashboardPeriod.Custom,
            new DateOnly(2026, 11, 30),
            new DateOnly(2026, 11, 1));

        _validator.Validate(query).IsValid.Should().BeFalse();
    }

    [Fact]
    public void CustomRange_RejectsRangesOverTwoYears()
    {
        var query = new GetDashboardQuery(
            DashboardPeriod.Custom,
            new DateOnly(2024, 1, 1),
            new DateOnly(2026, 11, 30));

        _validator.Validate(query).IsValid.Should().BeFalse();
    }
}
