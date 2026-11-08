using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

/// <summary>
/// Manages supported languages/locales for the current tenant.
/// </summary>
public interface ILocalizationService
{
    Task<IEnumerable<LanguageDto>> GetLanguagesAsync();

    /// <summary>Activates or deactivates the given language for the current tenant. The default language cannot be deactivated.</summary>
    Task<LanguageDto> SetActiveAsync(Guid id, bool isActive);

    /// <summary>Sets the given language as the tenant's default (and implicitly active) language.</summary>
    Task<LanguageDto> SetDefaultAsync(Guid id);
}
