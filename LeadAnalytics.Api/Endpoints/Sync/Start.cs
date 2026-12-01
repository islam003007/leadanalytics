using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Sync;

internal class Start : IEndpoint
{
    public Feature Feature => Feature.Sync;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/sync", async Task<Results<Ok<SyncLeadsResponse>, ProblemHttpResult>> (
            ICommandHandler<SyncLeadsCommand, SyncLeadsResponse> handler,
            CancellationToken cancellationToken,
            SyncLeadsCommand.SyncMode mode = SyncLeadsCommand.SyncMode.Incremental) =>
        {
            var result = await handler.HandleAsync(new SyncLeadsCommand(mode), cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).RequireAuthorization();
    }
}
