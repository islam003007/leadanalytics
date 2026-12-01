using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace LeadAnalytics.Application.Features.Leads;

public record GetLeadFilterOptionsQuery : IQuery<GetLeadFilterOptionsResponse>;

public record GetLeadFilterOptionsResponse(
    IReadOnlyList<GetLeadFilterOptionsResponse.Option> Statuses,
    IReadOnlyList<GetLeadFilterOptionsResponse.Option> Sources,
    IReadOnlyList<GetLeadFilterOptionsResponse.Option> Assignees)
{
    public record Option(string Id, string Name, int Count);
}

internal class GetLeadFilterOptionsQueryHandler(IAppDbContext dbContext) :
    IQueryHandler<GetLeadFilterOptionsQuery, GetLeadFilterOptionsResponse>
{
    public async Task<Result<GetLeadFilterOptionsResponse>> HandleAsync(
        GetLeadFilterOptionsQuery query,
        CancellationToken cancellationToken)
    {
        var leads = dbContext.Leads
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        var statuses = await leads
            .GroupBy(x => new { x.StatusId, x.StatusName })
            .Select(g => new
            {
                g.Key.StatusId,
                g.Key.StatusName,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var sources = await leads
            .GroupBy(x => new { x.SourceId, x.SourceName })
            .Select(g => new
            {
                g.Key.SourceId,
                g.Key.SourceName,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var assignees = await leads
            .GroupBy(x => new { x.AssignedToId, x.AssignedToName })
            .Select(g => new
            {
                g.Key.AssignedToId,
                g.Key.AssignedToName,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        return new GetLeadFilterOptionsResponse(
            statuses
                .Select(x => new GetLeadFilterOptionsResponse.Option(
                    x.StatusId ?? "unknown",
                    string.IsNullOrWhiteSpace(x.StatusName) ? x.StatusId ?? "Unknown" : x.StatusName,
                    x.Count))
                .ToList(),
            sources
                .Select(x => new GetLeadFilterOptionsResponse.Option(
                    x.SourceId ?? "unknown",
                    string.IsNullOrWhiteSpace(x.SourceName) ? x.SourceId ?? "Unknown" : x.SourceName,
                    x.Count))
                .ToList(),
            assignees
                .Select(x => new GetLeadFilterOptionsResponse.Option(
                    x.AssignedToId?.ToString() ?? "unassigned",
                    string.IsNullOrWhiteSpace(x.AssignedToName)
                        ? x.AssignedToId is null ? "Unassigned" : $"User #{x.AssignedToId}"
                        : x.AssignedToName,
                    x.Count))
                .ToList());
    }
}
