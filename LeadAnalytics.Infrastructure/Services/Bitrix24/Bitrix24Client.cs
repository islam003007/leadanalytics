using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Infrastructure.Services.Bitrix24;

internal sealed class Bitrix24Client(
    Bitrix24ApiClient apiClient,
    BitrixLeadMapper mapper,
    IOptions<Bitrix24Options> options) : IBitrix24Client
{
    public async Task<Result<BitrixLeadPage>> GetLeadsAsync(
        BitrixLeadQuery query,
        CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured)
            return Result.Failure<BitrixLeadPage>(IntegrationErrors.NotConfigured());

        var pageResult = await apiClient.GetLeadsPageAsync(query, cancellationToken);

        if (!pageResult.IsSuccess)
            return Result.Failure<BitrixLeadPage>(pageResult.Error);

        var items = pageResult.Value.Items ?? [];
        return new BitrixLeadPage(
            items.Select(mapper.Map).ToList(),
            items.Count >= query.PageSize);
    }

    public async Task<Result<BitrixLead>> GetLeadAsync(
        long bitrixId,
        CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured)
            return Result.Failure<BitrixLead>(IntegrationErrors.NotConfigured());

        var result = await apiClient.GetLeadAsync(bitrixId, cancellationToken);

        if (!result.IsSuccess)
            return Result.Failure<BitrixLead>(result.Error);

        return Result.Success(mapper.Map(result.Value));
    }
}
