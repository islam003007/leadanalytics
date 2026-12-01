using LeadAnalytics.Api.Constants;
using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Endpoints.Integrations;

internal class Bitrix24Webhook : IEndpoint
{
    public Feature Feature => Feature.Integrations;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/integrations/bitrix24/webhook", async Task<Results<Ok, ProblemHttpResult>> (
            HttpRequest request,
            ICommandHandler<ProcessBitrixWebhookCommand> handler,
            ILogger<Bitrix24Webhook> logger,
            CancellationToken cancellationToken) =>
        {
            if (request.ContentLength > IntegrationConstants.WebhookMaxBodyBytes)
            {
                logger.LogWarning(
                    "Bitrix24 webhook payload exceeded the {MaxBytes} byte limit. ContentLength={ContentLength}. Ignoring.",
                    IntegrationConstants.WebhookMaxBodyBytes,
                    request.ContentLength);

                return TypedResults.Ok();
            }

            IFormCollection form;

            try
            {
                form = await request.ReadFormAsync(cancellationToken);
            }
            catch (Exception exception) when (
                exception is InvalidDataException
                    or IOException
                    or BadHttpRequestException)
            {
                logger.LogWarning(
                    exception,
                    "Bitrix24 webhook form payload could not be read. Ignoring.");

                return TypedResults.Ok();
            }

            var payload = form.ToDictionary(
                x => x.Key,
                x => (string?)x.Value.ToString(),
                StringComparer.OrdinalIgnoreCase);

            var result = await handler.HandleAsync(
                new ProcessBitrixWebhookCommand(payload),
                cancellationToken);

            if (result.IsSuccess)
                return TypedResults.Ok();

            if (IsIgnoredWebhookError(result.Error))
                return TypedResults.Ok();

            logger.LogError(
                "Bitrix24 webhook processing failed: {Code} {Description}",
                result.Error.Code,
                result.Error.Description);

            return TypedResults.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Bitrix24 webhook processing failed.");
        })
        .ExcludeFromDescription();
    }

    private static bool IsIgnoredWebhookError(Error error) =>
        error.Code is IntegrationErrors.InvalidWebhookPayloadCode
            or IntegrationErrors.UnsupportedEventCode
            or IntegrationErrors.InvalidWebhookTokenCode
            or IntegrationErrors.NotConfiguredCode;
}
