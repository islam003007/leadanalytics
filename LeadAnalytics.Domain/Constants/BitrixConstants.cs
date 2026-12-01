namespace LeadAnalytics.Domain.Constants;

public static class BitrixConstants
{
    public const int LeadsPerPage = 50;
    public const int DefaultSyncIntervalMinutes = 5;
    public const int MaxSyncIntervalMinutes = 1440;
    public const int SyncOverlapMinutes = 2;
    public const int MaxPagesPerSync = 1000;
    public const long LeadEntityTypeId = 1;
}
