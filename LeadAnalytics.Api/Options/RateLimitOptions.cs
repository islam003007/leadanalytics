namespace LeadAnalytics.Api.Options;

public class RateLimitOptions
{
    public const string SectionName = "RateLimit";

    public int LoginPermitLimit { get; set; } = 5;
    public int LoginWindowSeconds { get; set; } = 60;
}
