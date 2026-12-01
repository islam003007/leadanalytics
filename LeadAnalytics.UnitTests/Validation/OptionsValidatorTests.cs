using LeadAnalytics.Application.Features.Dashboard.Common;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

namespace LeadAnalytics.UnitTests.Validation;

public class OptionsValidatorTests
{
    [Fact]
    public void Bitrix24_Disabled_DoesNotRequireUrl()
    {
        var result = new Bitrix24OptionsValidator().Validate(null, new Bitrix24Options
        {
            Enabled = false,
            WebhookUrl = string.Empty
        });

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Bitrix24_Enabled_RequiresAbsoluteHttpsUrl()
    {
        var result = new Bitrix24OptionsValidator().Validate(null, new Bitrix24Options
        {
            Enabled = true,
            WebhookUrl = "not-a-url"
        });

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public void Bitrix24_ValidConfiguration_Passes()
    {
        var result = new Bitrix24OptionsValidator().Validate(null, new Bitrix24Options
        {
            Enabled = true,
            WebhookUrl = "https://example.test/rest/1/token/",
            PortalUrl = "https://example.test"
        });

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Analytics_ValidTimeZone_Passes()
    {
        var result = new AnalyticsOptionsValidator().Validate(null, new AnalyticsOptions
        {
            TimeZone = "Africa/Cairo"
        });

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Analytics_InvalidTimeZone_Fails()
    {
        var result = new AnalyticsOptionsValidator().Validate(null, new AnalyticsOptions
        {
            TimeZone = "Mars/Olympus"
        });

        result.Succeeded.Should().BeFalse();
    }
}
