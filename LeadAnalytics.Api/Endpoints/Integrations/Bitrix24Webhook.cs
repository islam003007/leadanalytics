using LeadAnalytics.Api.Constants;
using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Integrations.Bitrix24;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace LeadAnalytics.Api.Endpoints.Integrations;

internal class Bitrix24Webhook : IEndpoint
{
    public Feature Feature => Feature.Integrations;
    public EndpointArea Area => EndpointArea.Standard;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/integrations/bitrix24/webhook", async Task<Results<Ok, ProblemHttpResult>>(
            HttpRequest request,
            ICommandHandler<ProcessBitrixWebhookCommand> handler,
            CancellationToken cancellationToken) =>
        {
            if (request.ContentLength > IntegrationConstants.WebhookMaxBodyBytes)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "Webhook payload too large.");
            }

            IFormCollection form;

            try
            {
                form = await request.ReadFormAsync(cancellationToken);
            }
            catch (InvalidDataException)
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid webhook payload.");
            }

            var payload = form.ToDictionary(
                x => x.Key,
                x => (string?)x.Value.ToString(),
                StringComparer.OrdinalIgnoreCase);

            var result = await handler.HandleAsync(
                new ProcessBitrixWebhookCommand(payload),
                cancellationToken);

            return result.Match(TypedResults.Ok, CustomResults.Problem);
        })
        .ExcludeFromDescription()
        .WithMetadata(new RequestSizeLimitAttribute(IntegrationConstants.WebhookMaxBodyBytes));
    }
}
