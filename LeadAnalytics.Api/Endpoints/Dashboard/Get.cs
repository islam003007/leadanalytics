using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Dashboard;
using LeadAnalytics.Application.Features.Dashboard.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Dashboard;

internal class Get : IEndpoint
{
    public Feature Feature => Feature.Dashboard;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/dashboard", async Task<Results<Ok<GetDashboardResponse>, ProblemHttpResult>>(
            IQueryHandler<GetDashboardQuery, GetDashboardResponse> handler,
            CancellationToken cancellationToken,
            DashboardPeriod period = DashboardPeriod.Last30Days,
            DateOnly? from = null,
            DateOnly? to = null,
            TrendGranularity? granularity = null) =>
        {
            var query = new GetDashboardQuery(period, from, to, granularity);
            var result = await handler.HandleAsync(query, cancellationToken);
            return result.Match(TypedResults.Ok, CustomResults.Problem);
        }).RequireAuthorization();
    }
}
