using System.Net;
using System.Text;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Infrastructure.Services.Bitrix24;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.UnitTests.Bitrix24;

public class Bitrix24ClientTests
{
    [Fact]
    public async Task GetLeadsAsync_MapsV2LeadAndReferenceData()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;

            if (path.EndsWith("/crm.status.list", StringComparison.Ordinal))
            {
                return Json("""
                    {"result":[
                      {"STATUS_ID":"NEW","NAME":"New"},
                      {"STATUS_ID":"WEB","NAME":"Website"}
                    ]}
                    """);
            }

            if (path.EndsWith("/user.get", StringComparison.Ordinal))
            {
                return Json("""
                    {"result":[{"ID":"8","NAME":"Mohamed","LAST_NAME":"Nady"}]}
                    """);
            }

            if (path.EndsWith("/crm.lead.list", StringComparison.Ordinal))
            {
                return Json("""
                    {"result":[{
                      "ID":"501",
                      "TITLE":"Mapped Lead",
                      "NAME":"Omar",
                      "LAST_NAME":"Hassan",
                      "STATUS_ID":"NEW",
                      "SOURCE_ID":"WEB",
                      "ASSIGNED_BY_ID":"8",
                      "DATE_CREATE":"2026-11-30T15:37:25+03:00",
                      "DATE_MODIFY":"2026-11-30T15:37:27+03:00",
                      "PHONE":[{"VALUE":"+201000000001","VALUE_TYPE":"WORK"}],
                      "EMAIL":[{"VALUE":"omar@example.com","VALUE_TYPE":"WORK"}]
                    }]}
                    """);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var options = Options.Create(new Bitrix24Options
        {
            Enabled = true,
            WebhookUrl = "https://example.test/rest/1/token/",
            ApiVersion = BitrixApiVersion.V2
        });

        var client = new Bitrix24Client(
            new HttpClient(handler),
            options,
            new Bitrix24RateLimiter(TimeProvider.System),
            TimeProvider.System,
            NullLogger<Bitrix24Client>.Instance);

        var result = await client.GetLeadsAsync(new BitrixLeadQuery(1, 50, null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var lead = result.Value.Items.Should().ContainSingle().Subject;
        lead.BitrixId.Should().Be(501);
        lead.Title.Should().Be("Mapped Lead");
        lead.Phone.Should().Be("+201000000001");
        lead.Email.Should().Be("omar@example.com");
        lead.StatusName.Should().Be("New");
        lead.SourceName.Should().Be("Website");
        lead.AssignedToName.Should().Be("Mohamed Nady");
        lead.CreatedAtUtc.Should().Be(new DateTime(2026, 11, 30, 12, 37, 25, DateTimeKind.Utc));
    }

    [Fact]
    public async Task GetLeadsAsync_MapsV3LeadAndReferenceData()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/crm.lead.list", StringComparison.Ordinal))
            {
                return Json("""
                    {"result":{"items":[{
                      "id":"701",
                      "title":"Mapped V3 Lead",
                      "name":"Omar",
                      "lastName":"Hassan",
                      "stageId":"NEW",
                      "sourceId":"WEB",
                      "assignedById":"8",
                      "createdTime":"2026-11-30T15:37:25+03:00",
                      "updatedTime":"2026-11-30T15:37:27+03:00",
                      "phone":[{"value":"+201000000001","valueTypeId":"WORK"}],
                      "email":[{"value":"omar@example.com","valueTypeId":"WORK"}],
                      "stage":{"name":"New"},
                      "source":{"name":"Website"},
                      "assignedBy":{"firstName":"Mohamed","lastName":"Nady"}
                    }]}}
                    """);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var options = Options.Create(new Bitrix24Options
        {
            Enabled = true,
            WebhookUrl = "https://example.test/rest/1/token/",
            ApiVersion = BitrixApiVersion.V3
        });

        var client = new Bitrix24Client(
            new HttpClient(handler),
            options,
            new Bitrix24RateLimiter(TimeProvider.System),
            TimeProvider.System,
            NullLogger<Bitrix24Client>.Instance);

        var result = await client.GetLeadsAsync(new BitrixLeadQuery(1, 50, null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var lead = result.Value.Items.Should().ContainSingle().Subject;
        lead.BitrixId.Should().Be(701);
        lead.Title.Should().Be("Mapped V3 Lead");
        lead.FirstName.Should().Be("Omar");
        lead.LastName.Should().Be("Hassan");
        lead.Phone.Should().Be("+201000000001");
        lead.Email.Should().Be("omar@example.com");
        lead.StatusId.Should().Be("NEW");
        lead.StatusName.Should().Be("New");
        lead.SourceId.Should().Be("WEB");
        lead.SourceName.Should().Be("Website");
        lead.AssignedToId.Should().Be(8);
        lead.AssignedToName.Should().Be("Mohamed Nady");
        lead.CreatedAtUtc.Should().Be(new DateTime(2026, 11, 30, 12, 37, 25, DateTimeKind.Utc));
        lead.UpdatedAtUtc.Should().Be(new DateTime(2026, 11, 30, 12, 37, 27, DateTimeKind.Utc));
    }

    [Fact]
    public async Task GetLeadsAsync_V3_FormatsModifiedSinceAsWholeSecondUtc()
    {
        var handler = new CapturingHttpMessageHandler();
        var options = Options.Create(new Bitrix24Options
        {
            Enabled = true,
            WebhookUrl = "https://example.test/rest/1/token/",
            ApiVersion = BitrixApiVersion.V3
        });

        var client = new Bitrix24Client(
            new HttpClient(handler),
            options,
            new Bitrix24RateLimiter(TimeProvider.System),
            TimeProvider.System,
            NullLogger<Bitrix24Client>.Instance);

        var modifiedSince = new DateTime(2026, 11, 30, 13, 37, 39, 265, DateTimeKind.Utc);

        var result = await client.GetLeadsAsync(
            new BitrixLeadQuery(1, 50, modifiedSince),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        handler.Body.Should().NotBeNull();
        handler.Body.Should().Contain("2026-11-30T13:37:39Z");
        handler.Body.Should().NotContain(".265");
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(handler(request));
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return Json("""{"result":{"items":[]}}""");
        }
    }
}
