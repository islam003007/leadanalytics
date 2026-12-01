using LeadAnalytics.Api.Endpoints;

namespace LeadAnalytics.Api.Extensions;

internal static class EndpointMapper
{
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        using var scope = app.ServiceProvider.CreateScope();

        var api = app.MapGroup("/api/v1");

        var standardGroup = api.MapGroup("")
            .WithTags("API");

        var adminGroup = api.MapGroup("/admin")
            .WithTags("Admin")
            .RequireAuthorization();

        foreach (var endpoint in scope.ServiceProvider.GetServices<IEndpoint>())
        {
            var targetGroup = endpoint.Area switch
            {
                EndpointArea.Admin => adminGroup,
                _ => standardGroup
            };

            endpoint.MapEndpoint(targetGroup);
        }

        return app;
    }
}
