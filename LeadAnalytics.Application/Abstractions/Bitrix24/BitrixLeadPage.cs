namespace LeadAnalytics.Application.Abstractions.Bitrix24;

public record BitrixLeadPage(IReadOnlyList<BitrixLead> Items, bool HasMore);
