namespace LeadAnalytics.Application.Features.Dashboard.Common;

public record TrendPoint(DateTime BucketStartUtc, string Label, int Count);
