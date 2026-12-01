using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Errors;
using LeadAnalytics.Application.Features.Dashboard.Common;
using LeadAnalytics.Domain.Leads;
using LeadAnalytics.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Dashboard;

internal class GetDashboardQueryHandler(
    IAppDbContext dbContext,
    IOptions<AnalyticsOptions> options,
    TimeProvider timeProvider) : IQueryHandler<GetDashboardQuery, GetDashboardResponse>
{
    public async Task<Result<GetDashboardResponse>> HandleAsync(
        GetDashboardQuery query,
        CancellationToken cancellationToken)
    {
        var timeZone = ResolveTimeZone();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var rangeResult = DateRangeResolver.Resolve(query.Period, query.From, query.To, timeZone, now);

        if (!rangeResult.IsSuccess)
            return Result.Failure<GetDashboardResponse>(rangeResult.Error);

        var range = rangeResult.Value;

        var leads = dbContext.Leads
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        var periodLeads = leads.Where(x =>
            x.CreatedAtUtc >= range.FromUtc &&
            x.CreatedAtUtc < range.ToUtc);

        var totals = await LoadTotalsAsync(leads, periodLeads, range, cancellationToken);
        var breakdowns = await LoadBreakdownsAsync(periodLeads, cancellationToken);
        var timestamps = await LoadTimestampsAsync(periodLeads, cancellationToken);

        var granularity = query.Granularity
            ?? TrendBucketBuilder.ResolveGranularity(range, query.Period);

        var trend = TrendBucketBuilder.Build(timestamps, range, granularity, timeZone);

        return BuildResponse(
            query,
            range,
            totals,
            breakdowns,
            trend,
            granularity,
            now,
            options.Value.TimeZone);
    }

    private TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new AppException(
                DashboardErrors.InvalidTimeZoneCode,
                $"The analytics time zone '{options.Value.TimeZone}' was not found.",
                new { options.Value.TimeZone });
        }
    }

    private static async Task<Totals> LoadTotalsAsync(
        IQueryable<Lead> leads,
        IQueryable<Lead> periodLeads,
        DateRange range,
        CancellationToken cancellationToken)
    {
        var totalLeads = await leads.CountAsync(cancellationToken);
        var newLeads = await periodLeads.CountAsync(cancellationToken);

        var previousNewLeads = await leads
            .Where(x => x.CreatedAtUtc >= range.PreviousFromUtc && x.CreatedAtUtc < range.PreviousToUtc)
            .CountAsync(cancellationToken);

        return new Totals(totalLeads, newLeads, previousNewLeads);
    }

    private static async Task<Breakdowns> LoadBreakdownsAsync(
        IQueryable<Lead> periodLeads,
        CancellationToken cancellationToken)
    {
        var statuses = await periodLeads
            .GroupBy(x => new { x.StatusId, x.StatusName })
            .Select(g => new { g.Key.StatusId, g.Key.StatusName, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var sources = await periodLeads
            .GroupBy(x => new { x.SourceId, x.SourceName })
            .Select(g => new { g.Key.SourceId, g.Key.SourceName, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var assignees = await periodLeads
            .GroupBy(x => new { x.AssignedToId, x.AssignedToName })
            .Select(g => new { g.Key.AssignedToId, g.Key.AssignedToName, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        return new Breakdowns(
            statuses
                .Select(x => new StatusRow(x.StatusId, x.StatusName, x.Count))
                .ToList(),
            sources
                .Select(x => new SourceRow(x.SourceId, x.SourceName, x.Count))
                .ToList(),
            assignees
                .Select(x => new AssigneeRow(x.AssignedToId, x.AssignedToName, x.Count))
                .ToList());
    }

    private static Task<List<DateTime>> LoadTimestampsAsync(
        IQueryable<Lead> periodLeads,
        CancellationToken cancellationToken) =>
        periodLeads
            .Select(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    private static GetDashboardResponse BuildResponse(
        GetDashboardQuery query,
        DateRange range,
        Totals totals,
        Breakdowns breakdowns,
        IReadOnlyList<TrendPoint> trend,
        TrendGranularity granularity,
        DateTime now,
        string timeZoneName)
    {
        var changePercent = totals.PreviousNewLeads == 0
            ? totals.NewLeads == 0 ? 0m : 100m
            : Math.Round(
                (totals.NewLeads - totals.PreviousNewLeads) * 100m / totals.PreviousNewLeads,
                1);

        return new GetDashboardResponse(
            new GetDashboardResponse.RangeResponse(
                range.FromLocalDate.ToString("yyyy-MM-dd"),
                range.ToLocalDate.ToString("yyyy-MM-dd"),
                query.Period.ToString(),
                timeZoneName,
                granularity.ToString()),
            new GetDashboardResponse.TotalsResponse(
                totals.TotalLeads,
                totals.NewLeads,
                totals.PreviousNewLeads,
                changePercent),
            breakdowns.Statuses
                .Select(x => new GetDashboardResponse.BreakdownItem(
                    x.Id,
                    ResolveName(x.Name, x.Id, "Unknown"),
                    x.Count))
                .ToList(),
            breakdowns.Sources
                .Select(x => new GetDashboardResponse.BreakdownItem(
                    x.Id,
                    ResolveName(x.Name, x.Id, "Unknown"),
                    x.Count))
                .ToList(),
            breakdowns.Assignees
                .Select(x => new GetDashboardResponse.BreakdownItem(
                    x.Id?.ToString(),
                    x.Id is null
                        ? "Unassigned"
                        : !string.IsNullOrWhiteSpace(x.Name)
                            ? x.Name
                            : $"User #{x.Id}",
                    x.Count))
                .ToList(),
            trend
                .Select(x => new GetDashboardResponse.TrendPointResponse(x.BucketStartUtc, x.Label, x.Count))
                .ToList(),
            now);
    }

    private static string ResolveName(string? name, string? id, string fallback) =>
        !string.IsNullOrWhiteSpace(name)
            ? name
            : !string.IsNullOrWhiteSpace(id)
                ? id
                : fallback;

    private sealed record Totals(int TotalLeads, int NewLeads, int PreviousNewLeads);

    private sealed record StatusRow(string? Id, string? Name, int Count);

    private sealed record SourceRow(string? Id, string? Name, int Count);

    private sealed record AssigneeRow(long? Id, string? Name, int Count);

    private sealed record Breakdowns(
        IReadOnlyList<StatusRow> Statuses,
        IReadOnlyList<SourceRow> Sources,
        IReadOnlyList<AssigneeRow> Assignees);
}
