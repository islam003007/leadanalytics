using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Features.Auth.Common;
using LeadAnalytics.Application.Features.Dashboard.Common;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Infrastructure.Database;
using LeadAnalytics.Infrastructure.Services.Auth;
using LeadAnalytics.Infrastructure.Services.Bitrix24;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddOptions<AdminOptions>()
            .Bind(configuration.GetSection(AdminOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<IntegrationOptions>()
            .Bind(configuration.GetSection(IntegrationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AnalyticsOptions>, AnalyticsOptionsValidator>();
        services.AddOptions<AnalyticsOptions>()
            .Bind(configuration.GetSection(AnalyticsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<Bitrix24Options>, Bitrix24OptionsValidator>();
        services.AddOptions<Bitrix24Options>()
            .Bind(configuration.GetSection(Bitrix24Options.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddScoped<IAdminAuthenticator, AdminAuthenticator>();
        services.AddScoped<IUserContext, HttpUserContext>();

        services.AddSingleton<Bitrix24RateLimiter>();
        services.AddHttpClient<IBitrix24Client, Bitrix24Client>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        if (configuration.GetValue("Bitrix24:BackgroundSyncEnabled", true))
            services.AddHostedService<BitrixSyncBackgroundService>();

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>();

        return services;
    }
}
