using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

namespace LeadAnalytics.UnitTests.Bitrix24;

public class BitrixSyncLockTests
{
    [Fact]
    public void TryEnter_IsExclusiveUntilExit()
    {
        var syncLock = new BitrixSyncLock();

        try
        {
            syncLock.TryEnter().Should().BeTrue();
            syncLock.TryEnter().Should().BeFalse();
        }
        finally
        {
            syncLock.Exit();
        }

        try
        {
            syncLock.TryEnter().Should().BeTrue();
        }
        finally
        {
            syncLock.Exit();
        }
    }
}
