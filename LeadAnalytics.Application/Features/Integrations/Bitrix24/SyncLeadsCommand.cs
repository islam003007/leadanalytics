using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Application.Features.Leads.Common;
using LeadAnalytics.Domain.Constants;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.Domain.Integrations;
using LeadAnalytics.SharedKernel;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24;

public record SyncLeadsCommand(SyncLeadsCommand.SyncMode Mode) : ICommand<SyncLeadsResponse>
{
    public enum SyncMode
    {
        Incremental,
        Full
    }
}

internal class SyncLeadsCommandValidator : AbstractValidator<SyncLeadsCommand>
{
    public SyncLeadsCommandValidator()
    {
        RuleFor(x => x.Mode)
            .IsInEnum();
    }
}

public record SyncLeadsResponse(
    int Fetched,
    int Applied,
    int MarkedDeleted,
    bool FullSync,
    DateTime CompletedAtUtc,
    DateTime? WatermarkUtc);

internal class SyncLeadsCommandHandler(
    IAppDbContext dbContext,
    IBitrix24Client bitrix24Client,
    LeadSynchronizer leadSynchronizer,
    BitrixSyncLock syncLock,
    IOptions<Bitrix24Options> options,
    TimeProvider timeProvider,
    ILogger<SyncLeadsCommandHandler> logger) : ICommandHandler<SyncLeadsCommand, SyncLeadsResponse>
{
    public async Task<Result<SyncLeadsResponse>> HandleAsync(
        SyncLeadsCommand command,
        CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured)
            return Result.Failure<SyncLeadsResponse>(IntegrationErrors.NotConfigured());

        if (!syncLock.TryEnter())
            return Result.Failure<SyncLeadsResponse>(IntegrationErrors.SyncAlreadyRunning());

        try
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var state = await dbContext.BitrixSyncStates
                .FindAsync([BitrixSyncState.SingletonId], cancellationToken);

            if (state is null)
            {
                state = BitrixSyncState.Create();
                dbContext.BitrixSyncStates.Add(state);
            }

            state.MarkAttempt(now);
            await dbContext.SaveChangesAsync(cancellationToken);

            var isFullSync = command.Mode == SyncLeadsCommand.SyncMode.Full || state.LastSuccessfulSyncAtUtc is null;
            DateTime? modifiedSince = isFullSync
                ? null
                : state.LastSuccessfulSyncAtUtc!.Value.AddMinutes(-BitrixConstants.SyncOverlapMinutes);

            var pageSize = Math.Clamp(options.Value.PageSize, 1, 100);
            var page = 1;
            var fetched = 0;
            var applied = 0;
            var seenBitrixIds = new HashSet<long>();
            DateTime? maxUpdatedAt = null;

            while (page <= BitrixConstants.MaxPagesPerSync)
            {
                var pageResult = await bitrix24Client.GetLeadsAsync(
                    new BitrixLeadQuery(page, pageSize, modifiedSince),
                    cancellationToken);

                if (!pageResult.IsSuccess)
                {
                    state.MarkFailure(now, pageResult.Error.Description);
                    await dbContext.SaveChangesAsync(cancellationToken);
                    return Result.Failure<SyncLeadsResponse>(pageResult.Error);
                }

                var items = pageResult.Value.Items;

                if (items.Count == 0)
                    break;

                fetched += items.Count;

                foreach (var item in items)
                {
                    seenBitrixIds.Add(item.BitrixId);

                    if (maxUpdatedAt is null || item.UpdatedAtUtc > maxUpdatedAt)
                        maxUpdatedAt = item.UpdatedAtUtc;
                }

                applied += await leadSynchronizer.UpsertAsync(items, cancellationToken);

                if (!pageResult.Value.HasMore)
                    break;

                page++;
            }

            if (page > BitrixConstants.MaxPagesPerSync)
            {
                var error = IntegrationErrors.SyncFailed(
                    $"The sync exceeded {BitrixConstants.MaxPagesPerSync} pages. Use a smaller range or increase the page limit.");
                state.MarkFailure(now, error.Description);
                await dbContext.SaveChangesAsync(cancellationToken);
                return Result.Failure<SyncLeadsResponse>(error);
            }

            var markedDeleted = isFullSync && fetched > 0
                ? await leadSynchronizer.MarkMissingDeletedAsync(seenBitrixIds, cancellationToken)
                : 0;

            var completedAt = timeProvider.GetUtcNow().UtcDateTime;

            // Advance the watermark to the sync completion time (not the newest row time).
            // Otherwise an incremental run re-fetches the same last batch forever. The
            // next query subtracts SyncOverlapMinutes, covering rows changed during this run.
            var watermark = maxUpdatedAt is not null && maxUpdatedAt > completedAt
                ? maxUpdatedAt.Value
                : completedAt;

            state.MarkSuccess(completedAt, watermark, fetched, isFullSync);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new SyncLeadsResponse(
                fetched,
                applied,
                markedDeleted,
                isFullSync,
                completedAt,
                watermark);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation is shutdown/request teardown, not a sync failure.
            throw;
        }
        catch (Exception exception)
        {
            await TryMarkFailureAsync(exception);
            throw;
        }
        finally
        {
            syncLock.Exit();
        }
    }

    private async Task TryMarkFailureAsync(Exception exception)
    {
        try
        {
            var state = await dbContext.BitrixSyncStates
                .FindAsync([BitrixSyncState.SingletonId], CancellationToken.None);

            if (state is null)
                return;

            state.MarkFailure(timeProvider.GetUtcNow().UtcDateTime, exception.Message);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception stateException)
        {
            logger.LogError(
                stateException,
                "Could not persist the Bitrix24 sync failure state after an unexpected exception.");
        }
    }
}
