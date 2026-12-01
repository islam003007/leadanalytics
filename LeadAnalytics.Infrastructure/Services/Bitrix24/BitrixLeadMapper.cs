using System.Globalization;
using LeadAnalytics.Application.Abstractions.Bitrix24;

namespace LeadAnalytics.Infrastructure.Services.Bitrix24;

internal sealed class BitrixLeadMapper(TimeProvider timeProvider)
{
    public BitrixLead Map(BitrixV3Lead lead)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var createdAt = ParseDate(lead.CreatedTime) ?? now;
        var updatedAt = ParseDate(lead.UpdatedTime) ?? createdAt;

        var phone = lead.Phone?
            .Select(x => x.Value)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        var email = lead.Email?
            .Select(x => x.Value)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        return new BitrixLead(
            lead.Id,
            BuildTitle(lead.Title, lead.Name, lead.LastName, lead.Id),
            lead.Name,
            lead.LastName,
            phone,
            email,
            lead.SourceId,
            lead.Source?.Name,
            lead.StageId,
            lead.Stage?.Name,
            lead.AssignedById,
            JoinName(lead.AssignedBy?.FirstName, lead.AssignedBy?.LastName),
            createdAt,
            updatedAt);
    }

    private static string BuildTitle(string? title, string? firstName, string? lastName, long bitrixId)
    {
        if (!string.IsNullOrWhiteSpace(title))
            return title;

        var name = JoinName(firstName, lastName);
        return string.IsNullOrWhiteSpace(name) ? $"Lead #{bitrixId}" : name;
    }

    private static string? JoinName(string? firstName, string? lastName)
    {
        var parts = new[] { firstName, lastName }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();

        return parts.Length == 0 ? null : string.Join(' ', parts);
    }

    private static DateTime? ParseDate(string? value) =>
        DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var parsed)
            ? parsed.UtcDateTime
            : null;
}
