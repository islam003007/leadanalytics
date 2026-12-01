using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Security;
using LeadAnalytics.Application.Features.Auth.Common;
using Microsoft.Extensions.Options;

namespace LeadAnalytics.Infrastructure.Services.Auth;

internal sealed class AdminAuthenticator(IOptions<AdminOptions> options) : IAdminAuthenticator
{
    public bool Validate(string username, string password)
    {
        var configured = options.Value;

        if (string.IsNullOrWhiteSpace(configured.Username) || string.IsNullOrWhiteSpace(configured.Password))
            return false;

        return SecretComparer.FixedTimeEquals(configured.Username, username)
            && SecretComparer.FixedTimeEquals(configured.Password, password);
    }
}
