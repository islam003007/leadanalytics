using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Errors;

public static class AuthErrors
{
    public const string InvalidCredentialsCode = "Auth.InvalidCredentials";
    public const string NotAuthenticatedCode = "Auth.NotAuthenticated";
    public const string NotConfiguredCode = "Auth.NotConfigured";

    public static Error InvalidCredentials() =>
        Error.Problem(InvalidCredentialsCode, "The username or password is incorrect.");

    public static Error NotAuthenticated() =>
        Error.Forbidden(NotAuthenticatedCode, "You must be signed in to access this resource.");

    public static Error NotConfigured() =>
        Error.Problem(NotConfiguredCode, "Admin credentials are not configured.");
}
