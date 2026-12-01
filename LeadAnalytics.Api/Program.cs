using LeadAnalytics.Api;
using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Api.Options;
using LeadAnalytics.Application;
using LeadAnalytics.Infrastructure;
using LeadAnalytics.Infrastructure.Database;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi(builder.Configuration);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Host.UseSerilog((context, services, logger) =>
{
    logger.ReadFrom.Configuration(context.Configuration);
});

var app = builder.Build();
var frontendOptions = app.Services.GetRequiredService<IOptions<FrontendOptions>>().Value;

await SeederRunner.ApplyMigrations(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "LeadAnalytics v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseForwardedHeaders();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (frontendOptions.ServeStaticFiles)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseCors(FrontendOptions.PolicyName);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapEndpoints();
app.MapHealthChecks("/health");

if (frontendOptions.ServeStaticFiles)
{
    // SPA fallback must not turn unknown API routes into the React shell.
    app.Map("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}

app.Run();

public partial class Program;
