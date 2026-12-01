using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.SharedKernel;
using FluentValidation;

namespace LeadAnalytics.Application.Features.Auth;

public record LoginCommand(string Username, string Password) : ICommand<LoginResponse>;

public record LoginResponse(string Username);

internal class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(200);
    }
}

internal class LoginCommandHandler(IAdminAuthService adminAuthService) :
    ICommandHandler<LoginCommand, LoginResponse>
{
    public async Task<Result<LoginResponse>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        var result = await adminAuthService.SignInAsync(
            command.Username,
            command.Password,
            cancellationToken);

        if (!result.IsSuccess)
            return Result.Failure<LoginResponse>(result.Error);

        return Result.Success(new LoginResponse(result.Value.Username));
    }
}
