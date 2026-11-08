using System.ComponentModel.DataAnnotations;

namespace Platform.Domain.Entities;

/// <summary>
/// A supported language/locale configured for a tenant.
/// </summary>
public class SupportedLanguage
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string CultureCode { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public bool IsDefault { get; set; }
}
