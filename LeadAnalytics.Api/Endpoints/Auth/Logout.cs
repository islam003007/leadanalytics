using LeadAnalytics.Api.Authentication;
using LeadAnalytics.Api.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Auth;

internal class Logout : IEndpoint
{
    public Feature Feature => Feature.Auth;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/logout", async Task<Results<NoContent, ProblemHttpResult>>(
            IAdminSessionService sessionService,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            await sessionService.SignOutAsync(httpContext, cancellationToken);
            return TypedResults.NoContent();
        }).RequireAuthorization();
    }
}
