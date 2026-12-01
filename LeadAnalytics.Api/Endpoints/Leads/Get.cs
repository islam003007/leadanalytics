using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Leads;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Leads;

internal class Get : IEndpoint
{
    public Feature Feature => Feature.Leads;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/leads/{id:guid}", async Task<Results<Ok<GetLeadByIdResponse>, ProblemHttpResult>> (
            Guid id,
            IQueryHandler<GetLeadByIdQuery, GetLeadByIdResponse> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetLeadByIdQuery(id), cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).RequireAuthorization();
    }
}
