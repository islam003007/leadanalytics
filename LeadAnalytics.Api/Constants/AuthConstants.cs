namespace LeadAnalytics.Api.Constants;

public static class AuthConstants
{
    public const string CookieName = "LeadAnalytics.Auth";
    public const string LoginRateLimitPolicy = "login";
    public static readonly TimeSpan SessionDuration = TimeSpan.FromHours(8);
}
