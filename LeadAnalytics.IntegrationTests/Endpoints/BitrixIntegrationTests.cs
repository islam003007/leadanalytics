using LeadAnalytics.Application.Abstractions.Bitrix24;

namespace LeadAnalytics.IntegrationTests.Endpoints;

public class BitrixIntegrationTests : IntegrationTestBase
{
    public BitrixIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Webhook_AddsLeadAndIsIdempotent()
    {
        Factory.Bitrix24.Add(CreateBitrixLead(501, "Webhook Lead"));

        var first = await PostWebhookAsync("ONCRMLEADADD", 501, IntegrationTestWebAppFactory.OutboundWebhookToken);
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await PostWebhookAsync("ONCRMLEADADD", 501, IntegrationTestWebAppFactory.OutboundWebhookToken);
        second.StatusCode.Should().Be(HttpStatusCode.OK);

        var leads = await QueryDbAsync(db => Task.FromResult(db.Leads.ToList()));
        leads.Should().ContainSingle(x => x.BitrixId == 501);
        leads.Single(x => x.BitrixId == 501).Title.Should().Be("Webhook Lead");
    }

    [Fact]
    public async Task Webhook_RejectsInvalidToken()
    {
        Factory.Bitrix24.Add(CreateBitrixLead(502, "Rejected Lead"));

        var response = await PostWebhookAsync("ONCRMLEADADD", 502, "wrong-token");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Webhook_DeleteSoftDeletesLead()
    {
        Factory.Bitrix24.Add(CreateBitrixLead(503, "Deleted Lead"));
        (await PostWebhookAsync("ONCRMLEADADD", 503, IntegrationTestWebAppFactory.OutboundWebhookToken)).EnsureSuccessStatusCode();

        var response = await PostWebhookAsync("ONCRMLEADDELETE", 503, IntegrationTestWebAppFactory.OutboundWebhookToken);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var lead = await QueryDbAsync(db => Task.FromResult(db.Leads.Single(x => x.BitrixId == 503)));
        lead.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Sync_FetchesLeadsAndUpdatesState()
    {
        Factory.Bitrix24.Add(CreateBitrixLead(601, "Sync Lead 1"));
        Factory.Bitrix24.Add(CreateBitrixLead(602, "Sync Lead 2"));

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/bitrix24/sync?mode=Full");
        request.Headers.Add("X-Integration-Key", IntegrationTestWebAppFactory.IntegrationApiKey);

        var response = await Client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<SyncResponse>();
        body!.Fetched.Should().Be(2);
        body.FullSync.Should().BeTrue();

        var leads = await QueryDbAsync(db => Task.FromResult(db.Leads.ToList()));
        leads.Should().HaveCount(2);

        var status = await QueryDbAsync(db => Task.FromResult(db.BitrixSyncStates.Single()));
        status.LastFullSyncAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Webhook_UpdatesExistingLead()
    {
        var initial = CreateBitrixLead(505, "Initial Title");
        Factory.Bitrix24.Add(initial);
        (await PostWebhookAsync("ONCRMLEADADD", 505, IntegrationTestWebAppFactory.OutboundWebhookToken)).EnsureSuccessStatusCode();

        var updated = initial with
        {
            Title = "Updated Title",
            UpdatedAtUtc = initial.UpdatedAtUtc.AddMinutes(1)
        };
        Factory.Bitrix24.LeadsById[505] = updated;

        (await PostWebhookAsync("ONCRMLEADUPDATE", 505, IntegrationTestWebAppFactory.OutboundWebhookToken)).EnsureSuccessStatusCode();

        var lead = await QueryDbAsync(db => Task.FromResult(db.Leads.Single(x => x.BitrixId == 505)));
        lead.Title.Should().Be("Updated Title");
    }

    [Fact]
    public async Task Webhook_DoesNotOverwriteNewerLead()
    {
        var newer = CreateBitrixLead(504, "Newer Title");
        Factory.Bitrix24.Add(newer);
        (await PostWebhookAsync("ONCRMLEADADD", 504, IntegrationTestWebAppFactory.OutboundWebhookToken)).EnsureSuccessStatusCode();

        Factory.Bitrix24.LeadsById[504] = CreateBitrixLead(504, "Older Title") with
        {
            UpdatedAtUtc = newer.UpdatedAtUtc.AddHours(-1)
        };

        (await PostWebhookAsync("ONCRMLEADUPDATE", 504, IntegrationTestWebAppFactory.OutboundWebhookToken)).EnsureSuccessStatusCode();

        var lead = await QueryDbAsync(db => Task.FromResult(db.Leads.Single(x => x.BitrixId == 504)));
        lead.Title.Should().Be("Newer Title");
    }

    [Fact]
    public async Task Sync_FullReconciliationSoftDeletesMissingLeads()
    {
        await SeedLeadAsync(CreateLead(999, "Stale Local Lead"));
        Factory.Bitrix24.Add(CreateBitrixLead(701, "Current Lead"));

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/bitrix24/sync?mode=Full");
        request.Headers.Add("X-Integration-Key", IntegrationTestWebAppFactory.IntegrationApiKey);

        (await Client.SendAsync(request)).EnsureSuccessStatusCode();

        var stale = await QueryDbAsync(db => Task.FromResult(db.Leads.Single(x => x.BitrixId == 999)));
        stale.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Sync_AfterFull_RunsIncremental()
    {
        var lead = CreateBitrixLead(801, "Incremental Lead") with
        {
            UpdatedAtUtc = DateTime.UtcNow.AddMinutes(-10)
        };
        Factory.Bitrix24.Add(lead);

        var fullRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/bitrix24/sync?mode=Full");
        fullRequest.Headers.Add("X-Integration-Key", IntegrationTestWebAppFactory.IntegrationApiKey);
        (await Client.SendAsync(fullRequest)).EnsureSuccessStatusCode();

        var incrementalRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/bitrix24/sync?mode=Incremental");
        incrementalRequest.Headers.Add("X-Integration-Key", IntegrationTestWebAppFactory.IntegrationApiKey);
        var response = await Client.SendAsync(incrementalRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SyncResponse>();
        body!.FullSync.Should().BeFalse();
        body.Fetched.Should().Be(0);
    }

    [Fact]
    public async Task Sync_UnexpectedException_ReturnsServerErrorAndRecordsFailure()
    {
        Factory.Bitrix24.ThrowOnGetLeads = new InvalidOperationException("boom");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/bitrix24/sync?mode=Incremental");
        request.Headers.Add("X-Integration-Key", IntegrationTestWebAppFactory.IntegrationApiKey);

        var response = await Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);

        var state = await QueryDbAsync(db => Task.FromResult(db.BitrixSyncStates.FirstOrDefault()));
        state.Should().NotBeNull();
        state!.LastError.Should().Contain("boom");
    }

    [Fact]
    public async Task Sync_InvalidMode_ReturnsBadRequest()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/bitrix24/sync?mode=Sideways");
        request.Headers.Add("X-Integration-Key", IntegrationTestWebAppFactory.IntegrationApiKey);

        var response = await Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Sync_RequiresIntegrationKey()
    {
        var response = await Client.PostAsync("/api/v1/integrations/bitrix24/sync?mode=Full", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SyncNow_RequiresLogin()
    {
        var response = await Client.PostAsync("/api/v1/integrations/bitrix24/sync-now", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SyncNow_RunsIncrementalSyncForAuthenticatedAdmin()
    {
        Factory.Bitrix24.Add(CreateBitrixLead(901, "Admin Sync Lead"));
        await LoginAsync();

        var response = await Client.PostAsync("/api/v1/integrations/bitrix24/sync-now", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SyncResponse>();
        body!.Fetched.Should().Be(1);
        body.FullSync.Should().BeTrue();

        var leads = await QueryDbAsync(db => Task.FromResult(db.Leads.ToList()));
        leads.Should().ContainSingle(x => x.BitrixId == 901);
    }

    [Fact]
    public async Task Status_RequiresLogin()
    {
        var unauth = await Client.GetAsync("/api/v1/integrations/bitrix24/status");
        unauth.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        await LoginAsync();
        var auth = await Client.GetAsync("/api/v1/integrations/bitrix24/status");
        auth.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> PostWebhookAsync(string eventName, long bitrixId, string token)
    {
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["event"] = eventName,
            ["data[FIELDS][ID]"] = bitrixId.ToString(),
            ["auth[application_token]"] = token
        });

        return await Client.PostAsync("/api/v1/integrations/bitrix24/webhook", content);
    }

    private static BitrixLead CreateBitrixLead(long id, string title)
    {
        var now = DateTime.UtcNow;
        return new BitrixLead(
            id,
            title,
            "Bitrix",
            "Lead",
            $"+2011111{id:0000}",
            $"bitrix{id}@example.com",
            "WEB",
            "Website",
            "NEW",
            "New",
            1,
            "Test Rep",
            now,
            now);
    }

    private sealed record SyncResponse(int Fetched, int Applied, int MarkedDeleted, bool FullSync);
}
