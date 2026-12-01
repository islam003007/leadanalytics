using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Integrations;
using LeadAnalytics.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24;

public record GetSyncStatusQuery : IQuery<GetSyncStatusResponse>;

public record GetSyncStatusResponse(
    bool Enabled,
    bool Configured,
    bool WebhookConfigured,
    DateTime? LastSuccessfulSyncAtUtc,
    DateTime? LastFullSyncAtUtc,
    DateTime? LastAttemptAtUtc,
    string? LastError,
    int LastFetchedCount,
    int TotalLeads,
    DateTime GeneratedAtUtc);

internal class GetSyncStatusQueryHandler(
    IAppDbContext dbContext,
    IOptions<Bitrix24Options> options,
    TimeProvider timeProvider) : IQueryHandler<GetSyncStatusQuery, GetSyncStatusResponse>
{
    public async Task<Result<GetSyncStatusResponse>> HandleAsync(
        GetSyncStatusQuery query,
        CancellationToken cancellationToken)
    {
        var state = await dbContext.BitrixSyncStates
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == BitrixSyncState.SingletonId,
                cancellationToken);

        var totalLeads = await dbContext.Leads
            .AsNoTracking()
            .CountAsync(x => !x.IsDeleted, cancellationToken);

        return new GetSyncStatusResponse(
            options.Value.Enabled,
            options.Value.IsConfigured,
            options.Value.WebhookEnabled,
            state?.LastSuccessfulSyncAtUtc,
            state?.LastFullSyncAtUtc,
            state?.LastAttemptAtUtc,
            state?.LastError,
            state?.LastFetchedCount ?? 0,
            totalLeads,
            timeProvider.GetUtcNow().UtcDateTime);
    }
}
