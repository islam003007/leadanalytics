using System.ComponentModel.DataAnnotations;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

public class IntegrationOptions
{
    public const string SectionName = "Integration";

    [Required]
    public string ApiKey { get; set; } = string.Empty;
}
