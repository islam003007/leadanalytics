namespace LeadAnalytics.Application.Features.Leads.Common;

/// <summary>
/// Serializes lead mutations within the process. A webhook and a sync page can both
/// try to upsert the same Bitrix lead; this lock protects the load/apply/save section.
/// It is intentionally separate from <c>BitrixSyncLock</c>, which serializes whole syncs.
/// Lock order is always: sync lock -> lead write lock. Never acquire them in reverse.
/// </summary>
public sealed class LeadWriteLock
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task WaitAsync(CancellationToken cancellationToken) => _gate.WaitAsync(cancellationToken);

    public void Release() => _gate.Release();
}
