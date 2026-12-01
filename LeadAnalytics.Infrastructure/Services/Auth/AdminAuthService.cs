using System.Security.Claims;
using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Security;
using LeadAnalytics.Application.Constants;
using LeadAnalytics.Application.Errors;
using LeadAnalytics.Application.Features.Auth.Common;
using LeadAnalytics.SharedKernel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Infrastructure.Services.Auth;

internal sealed class AdminAuthService(
    IOptions<AdminOptions> options,
    IHttpContextAccessor httpContextAccessor) : IAdminAuthService
{
    public async Task<Result<AdminSession>> SignInAsync(
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        var configured = options.Value;

        if (string.IsNullOrWhiteSpace(configured.Username)
            || string.IsNullOrWhiteSpace(configured.Password))
        {
            return Result.Failure<AdminSession>(AuthErrors.NotConfigured());
        }

        if (!SecretComparer.FixedTimeEquals(configured.Username, username)
            || !SecretComparer.FixedTimeEquals(configured.Password, password))
        {
            return Result.Failure<AdminSession>(AuthErrors.InvalidCredentials());
        }

        var httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("Admin authentication requires an active HTTP request.");

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, configured.Username)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.Add(AdminAuthConstants.SessionDuration)
            });

        return Result.Success(new AdminSession(configured.Username));
    }

    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        var httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("Admin authentication requires an active HTTP request.");

        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
