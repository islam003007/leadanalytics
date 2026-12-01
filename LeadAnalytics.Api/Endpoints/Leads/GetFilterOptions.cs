using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Leads;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Leads;

internal class GetFilterOptions : IEndpoint
{
    public Feature Feature => Feature.Leads;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/leads/filter-options", async Task<Results<Ok<GetLeadFilterOptionsResponse>, ProblemHttpResult>> (
            IQueryHandler<GetLeadFilterOptionsQuery, GetLeadFilterOptionsResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetLeadFilterOptionsQuery(), cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).RequireAuthorization();
    }
}
