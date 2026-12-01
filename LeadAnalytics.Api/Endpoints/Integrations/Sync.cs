using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Integrations;

internal class Sync : IEndpoint
{
    public Feature Feature => Feature.Integrations;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/integrations/bitrix24/sync", async Task<Results<Ok<SyncLeadsResponse>, ProblemHttpResult>>(
            ICommandHandler<SyncLeadsCommand, SyncLeadsResponse> handler,
            CancellationToken cancellationToken,
            SyncMode mode = SyncMode.Incremental) =>
        {
            var result = await handler.HandleAsync(new SyncLeadsCommand(mode), cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).AddEndpointFilter<Authentication.IntegrationApiKeyFilter>();
    }
}
