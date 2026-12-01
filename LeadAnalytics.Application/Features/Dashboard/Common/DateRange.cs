namespace LeadAnalytics.Application.Features.Dashboard.Common;

public record DateRange(
    DateTime FromUtc,
    DateTime ToUtc,
    DateOnly FromLocalDate,
    DateOnly ToLocalDate,
    DateTime PreviousFromUtc,
    DateTime PreviousToUtc);
