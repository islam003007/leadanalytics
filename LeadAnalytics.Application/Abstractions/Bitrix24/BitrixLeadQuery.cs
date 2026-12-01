namespace LeadAnalytics.Application.Abstractions.Bitrix24;

public record BitrixLeadQuery(int Page, int PageSize, DateTime? ModifiedSinceUtc);
