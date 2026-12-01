using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.UnitTests.SharedKernel;

public class ResultTests
{
    [Fact]
    public void Success_HoldsValue()
    {
        Result<int> result = 42;

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_ExposesError()
    {
        var error = Error.NotFound("Test.NotFound", "Not found.");
        var result = Result.Failure<int>(error);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
