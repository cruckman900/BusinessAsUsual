using System.ComponentModel.DataAnnotations;

namespace Platform.Domain.Entities;

/// <summary>
/// Tracks the last time a given platform report was generated for a tenant.
/// </summary>
public class ReportRun
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    /// <summary>Stable key identifying the report definition (e.g. "user-activity").</summary>
    [Required]
    [MaxLength(100)]
    public string ReportKey { get; set; } = string.Empty;

    public DateTime LastGeneratedAt { get; set; }

    public bool IsScheduled { get; set; }
}
