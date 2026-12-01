namespace LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

/// <summary>
/// Prevents overlapping full/incremental syncs. This is process-local and intended for
/// the current single-instance deployment; use a distributed lock for multiple API instances.
/// </summary>
public sealed class BitrixSyncLock
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public bool TryEnter() => _gate.Wait(0);

    public void Exit() => _gate.Release();
}
