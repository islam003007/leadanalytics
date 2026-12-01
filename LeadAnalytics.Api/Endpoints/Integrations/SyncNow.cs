using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Integrations;

internal class SyncNow : IEndpoint
{
    public Feature Feature => Feature.Integrations;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                "/integrations/bitrix24/sync-now",
                async Task<Results<Ok<SyncLeadsResponse>, ProblemHttpResult>>(
                    ICommandHandler<SyncLeadsCommand, SyncLeadsResponse> handler,
                    CancellationToken cancellationToken) =>
                {
                    var result = await handler.HandleAsync(
                        new SyncLeadsCommand(SyncMode.Incremental),
                        cancellationToken);

                    return result.Match(TypedResults.Ok, CustomResults.Problem);
                })
            .RequireAuthorization();
    }
}
