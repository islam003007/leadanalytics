namespace LeadAnalytics.Domain.Integrations;

public class BitrixSyncState
{
    public const int SingletonId = 1;
    public int Id { get; private set; } = SingletonId;
    public DateTime? LastSuccessfulSyncAtUtc { get; private set; }
    public DateTime? LastFullSyncAtUtc { get; private set; }
    public DateTime? LastAttemptAtUtc { get; private set; }
    public string? LastError { get; private set; }
    public int LastFetchedCount { get; private set; }

    private BitrixSyncState()
    {
    }

    public static BitrixSyncState Create() => new();

    public void MarkAttempt(DateTime at)
    {
        LastAttemptAtUtc = at;
    }

    public void MarkSuccess(DateTime at, DateTime watermark, int fetchedCount, bool fullSync)
    {
        LastAttemptAtUtc = at;
        LastSuccessfulSyncAtUtc = watermark;
        LastFetchedCount = fetchedCount;
        LastError = null;

        if (fullSync)
            LastFullSyncAtUtc = at;
    }

    public void MarkFailure(DateTime at, string error)
    {
        LastAttemptAtUtc = at;
        LastError = error.Length > 2000 ? error[..2000] : error;
    }
}
