using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Constants;
using LeadAnalytics.Application.Features.Leads;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Leads;

internal class GetAll : IEndpoint
{
    public Feature Feature => Feature.Leads;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/leads", async Task<Results<Ok<GetLeadsResponse>, ProblemHttpResult>>(
            IQueryHandler<GetLeadsQuery, GetLeadsResponse> handler,
            CancellationToken cancellationToken,
            string? search = null,
            string? statusId = null,
            string? sourceId = null,
            long? assignedToId = null,
            bool unassigned = false,
            string sortBy = "createdAt",
            string sortDir = "desc",
            int page = 1,
            int pageSize = PaginationConstants.DefaultPageSize,
            DateOnly? createdFrom = null,
            DateOnly? createdTo = null) =>
        {
            var query = new GetLeadsQuery(
                search,
                statusId,
                sourceId,
                assignedToId,
                unassigned,
                sortBy,
                sortDir,
                page,
                pageSize,
                createdFrom,
                createdTo);

            var result = await handler.HandleAsync(query, cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).RequireAuthorization();
    }
}
