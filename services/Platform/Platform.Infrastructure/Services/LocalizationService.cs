using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.SeedData;
using Microsoft.EntityFrameworkCore;
using Platform.Application.DTOs;
using Platform.Application.Interfaces;
using Platform.Domain.Entities;
using Platform.Infrastructure.Data;

namespace Platform.Infrastructure.Services;

/// <summary>
/// EF-backed implementation of <see cref="ILocalizationService"/>. Every tenant gets English (US)
/// seeded as the active default language the first time they're requested. For the built-in
/// demo/test company (<see cref="DemoTenant.CompanyId"/>), the fuller catalog (UK English,
/// Spanish, French) is also seeded (inactive) to showcase the feature with realistic data.
/// </summary>
public class LocalizationService : ILocalizationService
{
    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenant;

    public LocalizationService(PlatformDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<IEnumerable<LanguageDto>> GetLanguagesAsync()
    {
        await SeedDefaultsIfNeededAsync();

        var languages = await _db.SupportedLanguages
            .Where(l => l.CompanyId == _tenant.CompanyId)
            .OrderByDescending(l => l.IsDefault)
            .ThenBy(l => l.Name)
            .ToListAsync();

        return languages.Select(ToDto);
    }

    public async Task<LanguageDto> SetActiveAsync(Guid id, bool isActive)
    {
        var language = await _db.SupportedLanguages
            .FirstOrDefaultAsync(l => l.CompanyId == _tenant.CompanyId && l.Id == id);

        if (language is null)
        {
            throw new InvalidOperationException($"Unknown language '{id}'.");
        }

        if (language.IsDefault && !isActive)
        {
            // The default language can never be deactivated.
            return ToDto(language);
        }

        language.IsActive = isActive;
        await _db.SaveChangesAsync();

        return ToDto(language);
    }

    public async Task<LanguageDto> SetDefaultAsync(Guid id)
    {
        var languages = await _db.SupportedLanguages
            .Where(l => l.CompanyId == _tenant.CompanyId)
            .ToListAsync();

        var target = languages.FirstOrDefault(l => l.Id == id)
            ?? throw new InvalidOperationException($"Unknown language '{id}'.");

        foreach (var language in languages)
        {
            language.IsDefault = language.Id == id;
            if (language.Id == id)
            {
                language.IsActive = true;
            }
        }

        await _db.SaveChangesAsync();

        return ToDto(target);
    }

    private static LanguageDto ToDto(SupportedLanguage l) => new()
    {
        Id = l.Id,
        Name = l.Name,
        CultureCode = l.CultureCode,
        IsActive = l.IsActive,
        IsDefault = l.IsDefault
    };

    /// <summary>
    /// Seeds English (US) as the active default language for every tenant the first time it's
    /// accessed. The demo/test company additionally gets UK English, Spanish, and French seeded
    /// (inactive) so the management UI has realistic sample data to show.
    /// </summary>
    private async Task SeedDefaultsIfNeededAsync()
    {
        var hasData = await _db.SupportedLanguages.AnyAsync(l => l.CompanyId == _tenant.CompanyId);
        if (hasData)
        {
            return;
        }

        var languages = new List<SupportedLanguage>
        {
            new() { CompanyId = _tenant.CompanyId, Name = "English (US)", CultureCode = "en-US", IsActive = true, IsDefault = true }
        };

        if (_tenant.CompanyId == DemoTenant.CompanyId)
        {
            languages.Add(new SupportedLanguage { CompanyId = _tenant.CompanyId, Name = "English (UK)", CultureCode = "en-GB", IsActive = false, IsDefault = false });
            languages.Add(new SupportedLanguage { CompanyId = _tenant.CompanyId, Name = "Spanish", CultureCode = "es-ES", IsActive = false, IsDefault = false });
            languages.Add(new SupportedLanguage { CompanyId = _tenant.CompanyId, Name = "French", CultureCode = "fr-FR", IsActive = false, IsDefault = false });
        }

        _db.SupportedLanguages.AddRange(languages);
        await _db.SaveChangesAsync();
    }
}
