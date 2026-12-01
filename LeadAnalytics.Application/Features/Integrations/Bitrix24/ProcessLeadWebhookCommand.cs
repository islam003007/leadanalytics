using LeadAnalytics.Application.Abstractions;
using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Application.Features.Leads.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using FluentValidation;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24;

public record ProcessLeadWebhookCommand(BitrixWebhookEventType EventType, long BitrixId) : ICommand;

internal class ProcessLeadWebhookCommandValidator : AbstractValidator<ProcessLeadWebhookCommand>
{
    public ProcessLeadWebhookCommandValidator()
    {
        RuleFor(x => x.BitrixId)
            .GreaterThan(0);

        RuleFor(x => x.EventType)
            .IsInEnum();
    }
}

internal class ProcessLeadWebhookCommandHandler(
    IBitrix24Client bitrix24Client,
    LeadSynchronizer leadSynchronizer) : ICommandHandler<ProcessLeadWebhookCommand>
{
    public async Task<Result> HandleAsync(
        ProcessLeadWebhookCommand command,
        CancellationToken cancellationToken)
    {
        if (command.EventType == BitrixWebhookEventType.LeadDeleted)
        {
            await leadSynchronizer.MarkDeletedAsync(command.BitrixId, cancellationToken);
            return Result.Success();
        }

        var leadResult = await bitrix24Client.GetLeadAsync(command.BitrixId, cancellationToken);

        if (!leadResult.IsSuccess)
        {
            // A 404 means the lead was removed before we fetched it.
            if (leadResult.Error.Type == ErrorType.NotFound)
            {
                await leadSynchronizer.MarkDeletedAsync(command.BitrixId, cancellationToken);
                return Result.Success();
            }

            return Result.Failure(leadResult.Error);
        }

        await leadSynchronizer.UpsertAsync([leadResult.Value], cancellationToken);
        return Result.Success();
    }
}
