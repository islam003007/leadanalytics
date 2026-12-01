using System.ComponentModel.DataAnnotations;

namespace LeadAnalytics.Application.Features.Dashboard.Common;

public class AnalyticsOptions
{
    public const string SectionName = "Analytics";

    [Required]
    public string TimeZone { get; set; } = "Africa/Cairo";
}
