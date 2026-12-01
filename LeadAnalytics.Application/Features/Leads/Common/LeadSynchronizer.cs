using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Domain.Leads;
using Microsoft.EntityFrameworkCore;

namespace LeadAnalytics.Application.Features.Leads.Common;

internal sealed class LeadSynchronizer
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly LeadWriteLock _writeLock;

    public LeadSynchronizer(
        IAppDbContext dbContext,
        TimeProvider timeProvider,
        LeadWriteLock writeLock)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _writeLock = writeLock;
    }

    public async Task<int> UpsertAsync(IReadOnlyList<BitrixLead> leads, CancellationToken cancellationToken)
    {
        if (leads.Count == 0)
            return 0;

        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            var bitrixIds = leads
                .Select(x => x.BitrixId)
                .Distinct()
                .ToList();

            var existing = await _dbContext.Leads
                .Where(x => bitrixIds.Contains(x.BitrixId))
                .ToDictionaryAsync(x => x.BitrixId, cancellationToken);

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var applied = 0;

            foreach (var lead in leads)
            {
                var snapshot = ToSnapshot(lead);

                if (existing.TryGetValue(lead.BitrixId, out var entity))
                {
                    // Ignore an out-of-order webhook or page: never overwrite newer Bitrix data.
                    if (snapshot.UpdatedAtUtc < entity.UpdatedAtUtc)
                        continue;

                    entity.Apply(snapshot, now);
                }
                else
                {
                    entity = Lead.Create(snapshot, now);
                    _dbContext.Leads.Add(entity);
                    existing[lead.BitrixId] = entity;
                }

                applied++;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return applied;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<bool> MarkDeletedAsync(long bitrixId, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            var lead = await _dbContext.Leads
                .FirstOrDefaultAsync(x => x.BitrixId == bitrixId, cancellationToken);

            if (lead is null)
                return false;

            lead.MarkDeleted(_timeProvider.GetUtcNow().UtcDateTime);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task<int> MarkMissingDeletedAsync(
        IReadOnlyCollection<long> seenBitrixIds,
        CancellationToken cancellationToken)
    {
        if (seenBitrixIds.Count == 0)
            return 0;

        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            var ids = seenBitrixIds.ToHashSet();
            var missing = await _dbContext.Leads
                .Where(x => !x.IsDeleted && !ids.Contains(x.BitrixId))
                .ToListAsync(cancellationToken);

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            foreach (var lead in missing)
                lead.MarkDeleted(now);

            if (missing.Count > 0)
                await _dbContext.SaveChangesAsync(cancellationToken);

            return missing.Count;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private static LeadSnapshot ToSnapshot(BitrixLead lead) =>
        new(
            lead.BitrixId,
            string.IsNullOrWhiteSpace(lead.Title) ? $"Lead #{lead.BitrixId}" : lead.Title,
            lead.FirstName,
            lead.LastName,
            lead.Phone,
            lead.Email,
            lead.SourceId,
            lead.SourceName,
            lead.StatusId,
            lead.StatusName,
            lead.AssignedToId,
            lead.AssignedToName,
            lead.CreatedAtUtc,
            lead.UpdatedAtUtc);
}
