using LeadAnalytics.Domain.Leads;
using LeadAnalytics.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;

namespace LeadAnalytics.IntegrationTests;

[Collection("IntegrationTests")]
public abstract class IntegrationTestBase : IAsyncLifetime, IAsyncDisposable
{
    protected IntegrationTestWebAppFactory Factory { get; }
    protected HttpClient Client { get; }

    protected IntegrationTestBase(IntegrationTestWebAppFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    public virtual async ValueTask InitializeAsync()
    {
        await Factory.ResetDatabaseAsync();
    }

    public virtual async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await ValueTask.CompletedTask;
    }

    protected async Task LoginAsync()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = IntegrationTestWebAppFactory.AdminUsername,
            password = IntegrationTestWebAppFactory.AdminPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    protected async Task<T> QueryDbAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await query(dbContext);
    }

    protected async Task SeedLeadAsync(Lead lead)
    {
        await QueryDbAsync(async dbContext =>
        {
            dbContext.Leads.Add(lead);
            await dbContext.SaveChangesAsync();
            return true;
        });
    }

    protected static Lead CreateLead(
        long bitrixId,
        string title,
        string? statusId = "NEW",
        string? statusName = "New",
        string? sourceId = "WEB",
        string? sourceName = "Website",
        long? assignedToId = 1,
        string? assignedToName = "Test Rep",
        DateTime? createdAtUtc = null)
    {
        var created = createdAtUtc ?? DateTime.UtcNow;
        var snapshot = new LeadSnapshot(
            bitrixId,
            title,
            "Test",
            "Lead",
            $"+2010000{bitrixId:0000}",
            $"lead{bitrixId}@example.com",
            sourceId,
            sourceName,
            statusId,
            statusName,
            assignedToId,
            assignedToName,
            created,
            created);

        return Lead.Create(snapshot, DateTime.UtcNow);
    }
}
