using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Integrations;

internal class Status : IEndpoint
{
    public Feature Feature => Feature.Integrations;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/integrations/bitrix24/status", async Task<Results<Ok<GetSyncStatusResponse>, ProblemHttpResult>>(
            IQueryHandler<GetSyncStatusQuery, GetSyncStatusResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetSyncStatusQuery(), cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).RequireAuthorization();
    }
}
