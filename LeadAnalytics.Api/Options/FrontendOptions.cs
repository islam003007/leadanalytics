namespace LeadAnalytics.Api.Options;

public class FrontendOptions
{
    public const string SectionName = "Frontend";
    public const string PolicyName = "Frontend";

    public string[] AllowedOrigins { get; set; } = [];

    /// <summary>
    /// Enables serving the built React app from wwwroot. Local development uses Vite instead.
    /// </summary>
    public bool ServeStaticFiles { get; set; }
}
