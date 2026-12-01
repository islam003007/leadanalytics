using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.IntegrationTests;

public sealed class StubBitrix24Client : IBitrix24Client
{
    public List<BitrixLead> Leads { get; } = [];
    public Dictionary<long, BitrixLead> LeadsById { get; } = [];
    public Exception? ThrowOnGetLeads { get; set; }

    public void Reset()
    {
        Leads.Clear();
        LeadsById.Clear();
        ThrowOnGetLeads = null;
    }

    public void Add(BitrixLead lead)
    {
        Leads.Add(lead);
        LeadsById[lead.BitrixId] = lead;
    }

    public Task<Result<BitrixLeadPage>> GetLeadsAsync(
        BitrixLeadQuery query,
        CancellationToken cancellationToken)
    {
        if (ThrowOnGetLeads is not null)
            throw ThrowOnGetLeads;

        var filtered = query.ModifiedSinceUtc is null
            ? Leads
            : Leads.Where(x => x.UpdatedAtUtc > query.ModifiedSinceUtc.Value).ToList();

        var items = filtered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var hasMore = query.Page * query.PageSize < filtered.Count;
        return Task.FromResult<Result<BitrixLeadPage>>(new BitrixLeadPage(items, hasMore));
    }

    public Task<Result<BitrixLead>> GetLeadAsync(long bitrixId, CancellationToken cancellationToken)
    {
        return LeadsById.TryGetValue(bitrixId, out var lead)
            ? Task.FromResult<Result<BitrixLead>>(lead)
            : Task.FromResult(Result.Failure<BitrixLead>(LeadErrors.BitrixLeadNotFound(bitrixId)));
    }
}
