using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Abstractions.Bitrix24;

public interface IBitrix24Client
{
    Task<Result<BitrixLeadPage>> GetLeadsAsync(BitrixLeadQuery query, CancellationToken cancellationToken);
    Task<Result<BitrixLead>> GetLeadAsync(long bitrixId, CancellationToken cancellationToken);
}
