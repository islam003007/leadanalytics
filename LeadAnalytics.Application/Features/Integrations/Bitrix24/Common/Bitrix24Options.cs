using LeadAnalytics.Application.Abstractions.Bitrix24;
using LeadAnalytics.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace LeadAnalytics.Application.Features.Integrations.Bitrix24.Common;

public class Bitrix24Options
{
    public const string SectionName = "Bitrix24";

    public bool Enabled { get; set; } = true;

    public string WebhookUrl { get; set; } = string.Empty;

    public string OutboundToken { get; set; } = string.Empty;
    public string PortalUrl { get; set; } = string.Empty;
    public BitrixApiVersion ApiVersion { get; set; } = BitrixApiVersion.V3;

    [Range(1, BitrixConstants.MaxSyncIntervalMinutes)]
    public int SyncIntervalMinutes { get; set; } = BitrixConstants.DefaultSyncIntervalMinutes;

    [Range(1, 1000)]
    public int PageSize { get; set; } = BitrixConstants.LeadsPerPage;

    public bool BackgroundSyncEnabled { get; set; } = true;

    public bool IsConfigured =>
        Enabled && !string.IsNullOrWhiteSpace(WebhookUrl);

    public bool WebhookEnabled =>
        IsConfigured && !string.IsNullOrWhiteSpace(OutboundToken);
}
