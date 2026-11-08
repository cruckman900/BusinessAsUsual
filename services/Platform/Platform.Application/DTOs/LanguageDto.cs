namespace Platform.Application.DTOs;

/// <summary>
/// Describes a single supported language/locale available to the current tenant.
/// </summary>
public class LanguageDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CultureCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
}
