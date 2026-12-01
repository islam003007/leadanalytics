using LeadAnalytics.Domain.Constants;

namespace LeadAnalytics.Domain.Leads;

public class Lead
{
    public Guid Id { get; private set; }
    public long BitrixId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? SourceId { get; private set; }
    public string? SourceName { get; private set; }
    public string? StatusId { get; private set; }
    public string? StatusName { get; private set; }
    public long? AssignedToId { get; private set; }
    public string? AssignedToName { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime SyncedAtUtc { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAtUtc { get; private set; }

    public string DisplayName =>
        !string.IsNullOrWhiteSpace(Title)
            ? Title
            : string.Join(' ', new[] { FirstName, LastName }.Where(x => !string.IsNullOrWhiteSpace(x)));

    private Lead()
    {
    }

    public static Lead Create(LeadSnapshot snapshot, DateTime syncedAt)
    {
        var lead = new Lead
        {
            Id = Guid.CreateVersion7()
        };

        lead.Apply(snapshot, syncedAt);
        return lead;
    }

    public void Apply(LeadSnapshot snapshot, DateTime syncedAt)
    {
        BitrixId = snapshot.BitrixId;
        Title = Truncate(snapshot.Title, LeadConstants.TitleMaxLength)
            ?? $"Lead #{snapshot.BitrixId}";
        FirstName = Truncate(snapshot.FirstName, LeadConstants.NameMaxLength);
        LastName = Truncate(snapshot.LastName, LeadConstants.NameMaxLength);
        Phone = Truncate(snapshot.Phone, LeadConstants.PhoneMaxLength);
        Email = Truncate(snapshot.Email, LeadConstants.EmailMaxLength);
        SourceId = Truncate(snapshot.SourceId, LeadConstants.SourceIdMaxLength);
        SourceName = Truncate(snapshot.SourceName, LeadConstants.SourceNameMaxLength);
        StatusId = Truncate(snapshot.StatusId, LeadConstants.StatusIdMaxLength);
        StatusName = Truncate(snapshot.StatusName, LeadConstants.StatusNameMaxLength);
        AssignedToId = snapshot.AssignedToId;
        AssignedToName = Truncate(snapshot.AssignedToName, LeadConstants.AssignedToNameMaxLength);
        CreatedAtUtc = snapshot.CreatedAtUtc;
        UpdatedAtUtc = snapshot.UpdatedAtUtc;
        SyncedAtUtc = syncedAt;
        IsDeleted = false;
        DeletedAtUtc = null;
    }

    public void MarkDeleted(DateTime deletedAt)
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAtUtc = deletedAt;
        SyncedAtUtc = deletedAt;
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is not null && value.Length > maxLength
            ? value[..maxLength]
            : value;
}
