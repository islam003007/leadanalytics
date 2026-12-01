using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Domain.Errors;

public static class LeadErrors
{
    public const string NotFoundCode = "Leads.NotFound";
    public const string BitrixIdRequiredCode = "Leads.BitrixIdRequired";
    public const string BitrixLeadNotFoundCode = "Leads.BitrixLeadNotFound";

    public static Error NotFound(Guid id) =>
        Error.NotFound(NotFoundCode, $"The lead with the ID = {id} was not found.");

    public static Error BitrixIdRequired() =>
        Error.Problem(BitrixIdRequiredCode, "A positive Bitrix lead ID is required.");

    public static Error BitrixLeadNotFound(long bitrixId) =>
        Error.NotFound(BitrixLeadNotFoundCode, $"The Bitrix lead with the ID = {bitrixId} was not found.");
}
