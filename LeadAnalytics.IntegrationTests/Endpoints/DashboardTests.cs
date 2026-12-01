
namespace LeadAnalytics.IntegrationTests.Endpoints;

public class DashboardTests : IntegrationTestBase
{
    public DashboardTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await LoginAsync();

        var now = DateTime.UtcNow;
        await SeedLeadAsync(CreateLead(201, "Today Lead", "NEW", "New", "WEB", "Website", 1, "Alice", now));
        await SeedLeadAsync(CreateLead(202, "Yesterday Lead", "IN_PROCESS", "In Progress", "CALL", "Call", 2, "Bob", now.AddDays(-1)));
        await SeedLeadAsync(CreateLead(203, "Older Lead", "CONVERTED", "Good Lead", "WEB", "Website", 1, "Alice", now.AddDays(-10)));
    }

    [Fact]
    public async Task Dashboard_ReturnsTotalsAndBreakdowns()
    {
        var response = await Client.GetAsync("/api/v1/dashboard?period=Last30Days");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        body!.Totals.TotalLeads.Should().Be(3);
        body.Totals.NewLeads.Should().Be(3);
        body.ByStatus.Should().Contain(x => x.Name == "New" && x.Count == 1);
        body.BySource.Should().Contain(x => x.Name == "Website" && x.Count == 2);
        body.ByAssignee.Should().Contain(x => x.Name == "Alice" && x.Count == 2);
        body.Trend.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Dashboard_TodayIncludesOnlyTodayLeads()
    {
        var response = await Client.GetAsync("/api/v1/dashboard?period=Today");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        body!.Totals.NewLeads.Should().Be(1);
        body.Totals.TotalLeads.Should().Be(3);
    }

    [Fact]
    public async Task Dashboard_CustomRangeIsValidatedAndApplied()
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var from = now.AddDays(-20).ToString("yyyy-MM-dd");
        var to = now.ToString("yyyy-MM-dd");

        var response = await Client.GetAsync($"/api/v1/dashboard?period=Custom&from={from}&to={to}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        body!.Totals.NewLeads.Should().Be(3);
    }

    [Fact]
    public async Task Dashboard_CustomWithoutBothDates_ReturnsBadRequest()
    {
        var response = await Client.GetAsync("/api/v1/dashboard?period=Custom");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private sealed record DashboardResponse(Totals Totals, List<Breakdown> ByStatus, List<Breakdown> BySource, List<Breakdown> ByAssignee, List<Trend> Trend);
    private sealed record Totals(int TotalLeads, int NewLeads, int PreviousPeriodNewLeads, decimal ChangePercent);
    private sealed record Breakdown(string? Id, string Name, int Count);
    private sealed record Trend(DateTime BucketStartUtc, string Label, int Count);
}
