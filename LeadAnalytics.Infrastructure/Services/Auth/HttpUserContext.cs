using LeadAnalytics.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Http;

namespace LeadAnalytics.Infrastructure.Services.Auth;

internal sealed class HttpUserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    public bool IsAuthenticated =>
        httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public string? Username =>
        httpContextAccessor.HttpContext?.User.Identity?.Name;
}
