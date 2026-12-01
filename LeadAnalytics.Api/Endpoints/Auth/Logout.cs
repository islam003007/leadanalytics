using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Auth;

internal class Logout : IEndpoint
{
    public Feature Feature => Feature.Auth;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/logout", async Task<Results<NoContent, ProblemHttpResult>> (
            ICommandHandler<LogoutCommand> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new LogoutCommand(), cancellationToken);
            return result.Match(() => TypedResults.NoContent(), CustomResults.Problem);
        }).RequireAuthorization();
    }
}
