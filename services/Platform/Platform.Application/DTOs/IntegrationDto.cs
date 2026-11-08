namespace Platform.Application.DTOs;

/// <summary>
/// Describes a single third-party integration/API connection available to the current tenant.
/// </summary>
public class IntegrationDto
{
    /// <summary>Stable key identifying the integration (e.g. "slack").</summary>
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}
