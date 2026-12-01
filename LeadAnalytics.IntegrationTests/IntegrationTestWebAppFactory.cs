using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Infrastructure.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

namespace LeadAnalytics.IntegrationTests;

public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithImage("postgres:17-alpine")
        .Build();

    private Respawner? _respawner;

    public StubBitrix24Client Bitrix24 { get; } = new();
    public const string AdminUsername = "admin";
    public const string AdminPassword = "TestPassword123!";
    public const string IntegrationApiKey = "test-integration-key";
    public const string OutboundWebhookToken = "test-outbound-token";

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting("ConnectionStrings:Postgres", _database.GetConnectionString());
        builder.UseSetting("Admin:Username", AdminUsername);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("Integration:ApiKey", IntegrationApiKey);
        builder.UseSetting("Analytics:TimeZone", "Africa/Cairo");
        builder.UseSetting("Frontend:AllowedOrigins:0", "http://localhost:5173");
        builder.UseSetting("RateLimit:LoginPermitLimit", "1000");
        builder.UseSetting("RateLimit:LoginWindowSeconds", "60");
        builder.UseSetting("Bitrix24:Enabled", "true");
        builder.UseSetting("Bitrix24:WebhookUrl", "https://example.test/rest/1/test/");
        builder.UseSetting("Bitrix24:OutboundToken", OutboundWebhookToken);
        builder.UseSetting("Bitrix24:PortalUrl", "https://example.test");
        builder.UseSetting("Bitrix24:ApiVersion", "V3");
        builder.UseSetting("Bitrix24:BackgroundSyncEnabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IBitrix24Client>();
            services.AddSingleton<IBitrix24Client>(Bitrix24);
        });
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (_respawner is null)
        {
            await using var connection = new NpgsqlConnection(_database.GetConnectionString());
            await connection.OpenAsync();

            _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
            {
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude = ["public"],
                TablesToIgnore = ["__EFMigrationsHistory"]
            });
        }

        await using var resetConnection = new NpgsqlConnection(_database.GetConnectionString());
        await resetConnection.OpenAsync();
        await _respawner.ResetAsync(resetConnection);

        await dbContext.Database.ExecuteSqlRawAsync("DELETE FROM \"BitrixSyncStates\";");
        Bitrix24.Reset();
    }

    public override async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        await base.DisposeAsync();
    }
}

[CollectionDefinition("IntegrationTests")]
public class IntegrationTestsCollection : ICollectionFixture<IntegrationTestWebAppFactory>;
