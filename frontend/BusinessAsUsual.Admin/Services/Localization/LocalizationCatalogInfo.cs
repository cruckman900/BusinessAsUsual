namespace BusinessAsUsual.Admin.Services.Localization;

/// <summary>
/// Describes a single discovered .resx localization catalog (e.g. "CRM.Web - Shared Resources"),
/// including the base/neutral (English) file and every culture-specific sibling file found next
/// to it on disk.
/// </summary>
public class LocalizationCatalogInfo
{
    /// <summary>
    /// Stable identifier used in the Module dropdown (e.g. "CrmWeb.SharedResources").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-friendly display name shown in the Module dropdown (e.g. "CRM.Web / Shared Resources").
    /// </summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// Full path to the base English catalog file, e.g. ".../Resources/SharedResources.en-US.resx".
    /// This file is always used as the source of the English text shown for every key.
    /// </summary>
    public required string BaseFilePath { get; init; }

    /// <summary>
    /// Culture code used by the base file itself (usually "en-US"), so we don't offer it as a
    /// translation target (there's nothing to translate into itself).
    /// </summary>
    public required string BaseCultureCode { get; init; }

    /// <summary>
    /// Directory containing the catalog's .resx family, used to locate/create
    /// "{NamePrefix}.{culture}.resx" sibling files.
    /// </summary>
    public required string Directory { get; init; }

    /// <summary>
    /// File name prefix shared by every culture variant, e.g. "SharedResources" from
    /// "SharedResources.en-US.resx" / "SharedResources.fr.resx".
    /// </summary>
    public required string FileNamePrefix { get; init; }
}
