using LeadAnalytics.Api.Constants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace LeadAnalytics.Api.Authentication;

internal interface IAdminSessionService
{
    Task SignInAsync(HttpContext httpContext, string username, CancellationToken cancellationToken);

    Task SignOutAsync(HttpContext httpContext, CancellationToken cancellationToken);
}

internal sealed class AdminSessionService : IAdminSessionService
{
    public async Task SignInAsync(
        HttpContext httpContext,
        string username,
        CancellationToken cancellationToken)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.Add(AuthConstants.SessionDuration)
            });
    }

    public Task SignOutAsync(HttpContext httpContext, CancellationToken cancellationToken) =>
        httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
