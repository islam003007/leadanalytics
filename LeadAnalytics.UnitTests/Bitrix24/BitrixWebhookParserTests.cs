using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

namespace LeadAnalytics.UnitTests.Bitrix24;

public class BitrixWebhookParserTests
{
    [Theory]
    [InlineData("ONCRMLEADADD", BitrixWebhookEventType.LeadAdded)]
    [InlineData("ONCRMLEADUPDATE", BitrixWebhookEventType.LeadUpdated)]
    [InlineData("ONCRMLEADDELETE", BitrixWebhookEventType.LeadDeleted)]
    public void Parse_MapsSupportedEvents(string eventName, BitrixWebhookEventType expectedType)
    {
        var payload = new Dictionary<string, string?>
        {
            ["event"] = eventName,
            ["data[FIELDS][ID]"] = "123",
            ["auth[application_token]"] = "token"
        };

        var result = BitrixWebhookParser.Parse(payload);

        result.IsSuccess.Should().BeTrue();
        result.Value.Type.Should().Be(expectedType);
        result.Value.BitrixId.Should().Be(123);
        result.Value.ApplicationToken.Should().Be("token");
    }

    [Fact]
    public void Parse_AcceptsDataIdFallback()
    {
        var payload = new Dictionary<string, string?>
        {
            ["event"] = "ONCRMLEADUPDATE",
            ["data[ID]"] = "456"
        };

        var result = BitrixWebhookParser.Parse(payload);

        result.IsSuccess.Should().BeTrue();
        result.Value.BitrixId.Should().Be(456);
    }

    [Fact]
    public void Parse_RejectsMissingEvent()
    {
        var result = BitrixWebhookParser.Parse(new Dictionary<string, string?>
        {
            ["data[FIELDS][ID]"] = "123"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Integrations.Bitrix24.InvalidWebhookPayload");
    }

    [Fact]
    public void Parse_RejectsMissingId()
    {
        var result = BitrixWebhookParser.Parse(new Dictionary<string, string?>
        {
            ["event"] = "ONCRMLEADADD"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Integrations.Bitrix24.InvalidWebhookPayload");
    }

    [Fact]
    public void Parse_RejectsUnsupportedEvent()
    {
        var result = BitrixWebhookParser.Parse(new Dictionary<string, string?>
        {
            ["event"] = "ONCRMDEALADD",
            ["data[FIELDS][ID]"] = "123"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error.Code.Should().Be("Integrations.Bitrix24.UnsupportedEvent");
    }
}
