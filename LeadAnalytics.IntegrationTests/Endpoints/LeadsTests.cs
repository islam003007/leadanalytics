
namespace LeadAnalytics.IntegrationTests.Endpoints;

public class LeadsTests : IntegrationTestBase
{
    public LeadsTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await LoginAsync();

        await SeedLeadAsync(CreateLead(101, "Acme Website Lead", "NEW", "New", "WEB", "Website", 1, "Alice"));
        await SeedLeadAsync(CreateLead(102, "Acme Call Lead", "IN_PROCESS", "In Progress", "CALL", "Call", 2, "Bob"));
        await SeedLeadAsync(CreateLead(103, "Beta Website Lead", "CONVERTED", "Good Lead", "WEB", "Website", 1, "Alice"));
        await SeedLeadAsync(CreateLead(104, "Gamma Partner Lead", "IN_PROCESS", "In Progress", "PARTNER", "Existing Client", 2, "Bob"));
        await SeedLeadAsync(CreateLead(105, "Delta Email Lead", "PROCESSED", "Processed", "EMAIL", "E-Mail", null, null));
    }

    [Fact]
    public async Task List_ReturnsPagedLeads()
    {
        var response = await Client.GetAsync("/api/v1/leads?page=1&pageSize=2");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<LeadsResponse>();
        body!.TotalCount.Should().Be(5);
        body.TotalPages.Should().Be(3);
        body.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task List_SearchesAcrossNamePhoneAndEmail()
    {
        var nameResponse = await Client.GetAsync("/api/v1/leads?search=Acme");
        var nameBody = await nameResponse.Content.ReadFromJsonAsync<LeadsResponse>();
        nameBody!.TotalCount.Should().Be(2);
        nameBody.Items.Should().OnlyContain(x => x.Name.Contains("Acme"));

        var phoneResponse = await Client.GetAsync("/api/v1/leads?search=%2B20100000102");
        var phoneBody = await phoneResponse.Content.ReadFromJsonAsync<LeadsResponse>();
        phoneBody!.TotalCount.Should().Be(1);
        phoneBody.Items.Should().ContainSingle(x => x.Name == "Acme Call Lead");

        var emailResponse = await Client.GetAsync("/api/v1/leads?search=lead104%40example.com");
        var emailBody = await emailResponse.Content.ReadFromJsonAsync<LeadsResponse>();
        emailBody!.TotalCount.Should().Be(1);
        emailBody.Items.Should().ContainSingle(x => x.Name == "Gamma Partner Lead");
    }

    [Fact]
    public async Task List_FiltersByStatusAndSource()
    {
        var statusResponse = await Client.GetAsync("/api/v1/leads?statusId=IN_PROCESS");
        var statusBody = await statusResponse.Content.ReadFromJsonAsync<LeadsResponse>();
        statusBody!.TotalCount.Should().Be(2);

        var sourceResponse = await Client.GetAsync("/api/v1/leads?sourceId=WEB");
        var sourceBody = await sourceResponse.Content.ReadFromJsonAsync<LeadsResponse>();
        sourceBody!.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task List_FiltersByAssignee()
    {
        var response = await Client.GetAsync("/api/v1/leads?assignedToId=1&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<LeadsResponse>();

        body!.TotalCount.Should().Be(2);
        body.Items.Select(x => x.Name).Should().BeEquivalentTo(["Acme Website Lead", "Beta Website Lead"]);
    }

    [Fact]
    public async Task List_ReturnsSecondPage()
    {
        var response = await Client.GetAsync("/api/v1/leads?page=2&pageSize=2&sortBy=createdAt&sortDir=asc");
        var body = await response.Content.ReadFromJsonAsync<LeadsResponse>();

        body!.Page.Should().Be(2);
        body.TotalCount.Should().Be(5);
        body.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task List_FiltersUnassignedLeads()
    {
        var response = await Client.GetAsync("/api/v1/leads?unassigned=true&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<LeadsResponse>();

        body!.TotalCount.Should().Be(1);
        body.Items.Should().ContainSingle(x => x.Name == "Delta Email Lead");
    }

    [Fact]
    public async Task List_SortsByName()
    {
        var response = await Client.GetAsync("/api/v1/leads?sortBy=name&sortDir=asc&pageSize=10");
        var body = await response.Content.ReadFromJsonAsync<LeadsResponse>();

        body!.Items.Select(x => x.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Details_ReturnsLeadAndUnknownIdReturnsNotFound()
    {
        var list = await Client.GetAsync("/api/v1/leads?pageSize=10");
        var listBody = await list.Content.ReadFromJsonAsync<LeadsResponse>();
        var leadId = listBody!.Items.First().Id;

        var details = await Client.GetAsync($"/api/v1/leads/{leadId}");
        details.StatusCode.Should().Be(HttpStatusCode.OK);

        var missing = await Client.GetAsync($"/api/v1/leads/{Guid.NewGuid()}");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task FilterOptions_ReturnCounts()
    {
        var response = await Client.GetAsync("/api/v1/leads/filter-options");
        var body = await response.Content.ReadFromJsonAsync<FilterOptionsResponse>();

        body!.Statuses.Should().Contain(x => x.Name == "In Progress" && x.Count == 2);
        body.Sources.Should().Contain(x => x.Name == "Website" && x.Count == 2);
        body.Assignees.Should().Contain(x => x.Name == "Alice" && x.Count == 2);
        body.Assignees.Should().Contain(x => x.Name == "Unassigned" && x.Count == 1);
    }

    private sealed record LeadsResponse(List<LeadItem> Items, int Page, int TotalCount, int TotalPages);
    private sealed record LeadItem(string Id, string Name);
    private sealed record FilterOptionsResponse(List<Option> Statuses, List<Option> Sources, List<Option> Assignees);
    private sealed record Option(string Id, string Name, int Count);
}
