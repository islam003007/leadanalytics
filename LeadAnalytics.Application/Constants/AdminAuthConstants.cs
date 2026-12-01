namespace LeadAnalytics.Application.Constants;

public static class AdminAuthConstants
{
    public const string CookieName = "LeadAnalytics.Auth";
    public static readonly TimeSpan SessionDuration = TimeSpan.FromHours(8);
}
