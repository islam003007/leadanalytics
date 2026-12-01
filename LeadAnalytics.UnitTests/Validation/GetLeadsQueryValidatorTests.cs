using LeadAnalytics.Application.Features.Leads;

namespace LeadAnalytics.UnitTests.Validation;

public class GetLeadsQueryValidatorTests
{
    private readonly GetLeadsQueryValidator _validator = new();

    [Fact]
    public void ValidQuery_Passes()
    {
        var query = Query();

        var result = _validator.Validate(query);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidPage_Fails(int page)
    {
        var result = _validator.Validate(Query() with { Page = page });

        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void InvalidPageSize_Fails(int pageSize)
    {
        var result = _validator.Validate(Query() with { PageSize = pageSize });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void UnassignedCannotBeCombinedWithAssignedToId()
    {
        var result = _validator.Validate(Query() with { Unassigned = true, AssignedToId = 1 });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void InvalidSortField_Fails()
    {
        var result = _validator.Validate(Query() with { SortBy = "email" });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void InvalidSortDirection_Fails()
    {
        var result = _validator.Validate(Query() with { SortDir = "sideways" });

        result.IsValid.Should().BeFalse();
    }

    private static GetLeadsQuery Query() =>
        new(
            null,
            null,
            null,
            null,
            false,
            "createdAt",
            "desc",
            1,
            25,
            null,
            null);
}
