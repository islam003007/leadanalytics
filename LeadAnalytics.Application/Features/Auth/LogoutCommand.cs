using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Features.Auth;

public record LogoutCommand : ICommand;

internal class LogoutCommandHandler(IAdminAuthService adminAuthService) :
    ICommandHandler<LogoutCommand>
{
    public async Task<Result> HandleAsync(
        LogoutCommand command,
        CancellationToken cancellationToken)
    {
        await adminAuthService.SignOutAsync(cancellationToken);
        return Result.Success();
    }
}
