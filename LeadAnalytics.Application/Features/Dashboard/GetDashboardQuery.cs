using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Dashboard.Common;

namespace LeadAnalytics.Application.Features.Dashboard;

public record GetDashboardQuery(
    DashboardPeriod Period,
    DateOnly? From,
    DateOnly? To,
    TrendGranularity? Granularity) : IQuery<GetDashboardResponse>;

public record GetDashboardResponse(
    GetDashboardResponse.RangeResponse Range,
    GetDashboardResponse.TotalsResponse Totals,
    IReadOnlyList<GetDashboardResponse.BreakdownItem> ByStatus,
    IReadOnlyList<GetDashboardResponse.BreakdownItem> BySource,
    IReadOnlyList<GetDashboardResponse.BreakdownItem> ByAssignee,
    IReadOnlyList<GetDashboardResponse.TrendPointResponse> Trend,
    DateTime GeneratedAtUtc)
{
    public record RangeResponse(
        string From,
        string To,
        string Period,
        string TimeZone,
        string Granularity);

    public record TotalsResponse(
        int TotalLeads,
        int NewLeads,
        int PreviousPeriodNewLeads,
        decimal ChangePercent);

    public record BreakdownItem(string? Id, string Name, int Count);

    public record TrendPointResponse(DateTime BucketStartUtc, string Label, int Count);
}
