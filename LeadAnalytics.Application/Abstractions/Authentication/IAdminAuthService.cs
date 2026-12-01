using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Abstractions.Authentication;

public interface IAdminAuthService
{
    Task<Result<AdminSession>> SignInAsync(
        string username,
        string password,
        CancellationToken cancellationToken);

    Task SignOutAsync(CancellationToken cancellationToken);
}
