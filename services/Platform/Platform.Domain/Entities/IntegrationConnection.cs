using System.ComponentModel.DataAnnotations;

namespace Platform.Domain.Entities;

/// <summary>
/// A configured third-party integration/API connection for a tenant (e.g. Slack, Webhooks, SSO).
/// </summary>
public class IntegrationConnection
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    /// <summary>Stable key identifying the integration type (e.g. "slack").</summary>
    [Required]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(200)]
    public string? Icon { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
