using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Infrastructure.Services.Bitrix24;

internal sealed class BitrixSyncBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<Bitrix24Options> options,
    ILogger<BitrixSyncBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.BackgroundSyncEnabled)
        {
            logger.LogInformation("Bitrix24 background synchronization is disabled.");
            return;
        }

        await RunOnceAsync(stoppingToken);

        var interval = TimeSpan.FromMinutes(Math.Clamp(options.Value.SyncIntervalMinutes, 1, 1440));

        using var timer = new PeriodicTimer(interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await RunOnceAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is shutting down.
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.IsConfigured)
        {
            logger.LogWarning("Bitrix24 synchronization skipped: integration is not configured.");
            return;
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var handler = scope.ServiceProvider
                .GetRequiredService<ICommandHandler<SyncLeadsCommand, SyncLeadsResponse>>();

            var result = await handler.HandleAsync(
                new SyncLeadsCommand(SyncLeadsCommand.SyncMode.Incremental),
                cancellationToken);

            if (result.IsSuccess)
            {
                logger.LogInformation(
                    "Bitrix24 sync completed. Fetched={Fetched}, Applied={Applied}, Deleted={Deleted}, Full={Full}",
                    result.Value.Fetched,
                    result.Value.Applied,
                    result.Value.MarkedDeleted,
                    result.Value.FullSync);
            }
            else
            {
                logger.LogWarning(
                    "Bitrix24 sync failed. Code={Code}, Description={Description}",
                    result.Error.Code,
                    result.Error.Description);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Bitrix24 background synchronization failed unexpectedly.");
        }
    }
}
