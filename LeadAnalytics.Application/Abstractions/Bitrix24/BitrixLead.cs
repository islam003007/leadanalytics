namespace LeadAnalytics.Application.Abstractions.Bitrix24;

public record BitrixLead(
    long BitrixId,
    string Title,
    string? FirstName,
    string? LastName,
    string? Phone,
    string? Email,
    string? SourceId,
    string? SourceName,
    string? StatusId,
    string? StatusName,
    long? AssignedToId,
    string? AssignedToName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
