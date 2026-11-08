namespace Platform.Application.DTOs;

/// <summary>
/// Describes a single available platform report and, if it has ever been generated for the
/// current tenant, when it was last run.
/// </summary>
public class ReportDto
{
    /// <summary>Stable key identifying the report definition (e.g. "user-activity").</summary>
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsScheduled { get; set; }
    public DateTime? LastGenerated { get; set; }
}
