namespace LeadAnalytics.Infrastructure.Services.Bitrix24;

public sealed class Bitrix24RateLimiter(TimeProvider timeProvider)
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMilliseconds(500);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset _lastRequestAt = DateTimeOffset.MinValue;

    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var now = timeProvider.GetUtcNow();
            var nextAllowed = _lastRequestAt + MinimumInterval;

            if (nextAllowed > now)
                await Task.Delay(nextAllowed - now, cancellationToken);

            _lastRequestAt = timeProvider.GetUtcNow();
        }
        finally
        {
            _gate.Release();
        }
    }
}
