using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Abstractions.Security;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24;

public record ProcessBitrixWebhookCommand(IReadOnlyDictionary<string, string?> Payload) : ICommand;

internal class ProcessBitrixWebhookCommandHandler(
    IOptions<Bitrix24Options> options,
    ICommandHandler<ProcessLeadWebhookCommand> leadWebhookHandler,
    ILogger<ProcessBitrixWebhookCommandHandler> logger) :
    ICommandHandler<ProcessBitrixWebhookCommand>
{
    public async Task<Result> HandleAsync(
        ProcessBitrixWebhookCommand command,
        CancellationToken cancellationToken)
    {
        if (!options.Value.WebhookEnabled)
        {
            logger.LogWarning(
                "Bitrix24 webhook received while the integration is disabled. Ignoring.");
            return Result.Failure(IntegrationErrors.NotConfigured());
        }

        var parsed = BitrixWebhookParser.Parse(command.Payload);

        if (!parsed.IsSuccess)
        {
            logger.LogWarning(
                "Bitrix24 webhook payload was ignored: {Code} {Description}",
                parsed.Error.Code,
                parsed.Error.Description);
            return Result.Failure(parsed.Error);
        }

        if (!SecretComparer.FixedTimeEquals(options.Value.OutboundToken, parsed.Value.ApplicationToken))
        {
            logger.LogError(
                "Bitrix24 webhook token mismatch. Expected={ExpectedFingerprint} ({ExpectedLength}), Provided={ProvidedFingerprint} ({ProvidedLength})",
                SecretComparer.Fingerprint(options.Value.OutboundToken),
                options.Value.OutboundToken.Length,
                SecretComparer.Fingerprint(parsed.Value.ApplicationToken),
                parsed.Value.ApplicationToken?.Length ?? 0);

            return Result.Failure(IntegrationErrors.InvalidWebhookToken());
        }

        return await leadWebhookHandler.HandleAsync(
            new ProcessLeadWebhookCommand(parsed.Value.Type, parsed.Value.BitrixId),
            cancellationToken);
    }
}
