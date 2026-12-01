using LeadAnalytics.Api.Constants;
using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Security;
using LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;
using LeadAnalytics.Domain.Errors;
using LeadAnalytics.SharedKernel;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Api.Authentication;

internal sealed class IntegrationApiKeyFilter(IOptions<IntegrationOptions> options) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var expectedKey = options.Value.ApiKey;
        var providedKey = context.HttpContext.Request.Headers[IntegrationConstants.ApiKeyHeader].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(expectedKey)
            || !SecretComparer.FixedTimeEquals(expectedKey, providedKey))
        {
            return ValueTask.FromResult<object?>(
                CustomResults.Problem(Result.Failure(IntegrationErrors.InvalidApiKey())));
        }

        return next(context);
    }
}
