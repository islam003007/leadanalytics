using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Errors;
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

internal class LoginCommandHandler(IAdminAuthenticator adminAuthenticator) :
    ICommandHandler<LoginCommand, LoginResponse>
{
    public Task<Result<LoginResponse>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken)
    {
        if (!adminAuthenticator.Validate(command.Username, command.Password))
            return Task.FromResult(Result.Failure<LoginResponse>(AuthErrors.InvalidCredentials()));

        return Task.FromResult<Result<LoginResponse>>(new LoginResponse(command.Username));
    }
}
