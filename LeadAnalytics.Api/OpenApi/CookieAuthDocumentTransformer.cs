using LeadAnalytics.Application.Constants;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace LeadAnalytics.Api.OpenApi;

internal sealed class CookieAuthDocumentTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeId = "cookieAuth";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[SchemeId] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = AdminAuthConstants.CookieName,
            Description = "Sign in first (POST /api/v1/auth/login); the browser sends the cookie automatically."
        };

        return Task.CompletedTask;
    }
}
