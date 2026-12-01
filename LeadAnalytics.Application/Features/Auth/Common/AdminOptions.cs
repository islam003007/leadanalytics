using System.ComponentModel.DataAnnotations;

namespace LeadAnalytics.Application.Features.Auth.Common;

public class AdminOptions
{
    public const string SectionName = "Admin";

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
