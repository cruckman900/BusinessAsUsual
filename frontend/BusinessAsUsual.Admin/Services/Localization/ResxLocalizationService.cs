using System.Xml.Linq;

namespace BusinessAsUsual.Admin.Services.Localization;

/// <summary>
/// Discovers .resx localization catalogs across the solution and provides read/write access to
/// their entries. Reads/writes .resx files directly as XML (System.Xml.Linq) rather than via
/// System.Resources.ResXResourceReader/Writer, which pulls in System.Windows.Forms (Desktop-only)
/// and is unavailable/unwieldy in an ASP.NET Core app; the .resx format itself is just XML with a
/// well-known "data"/"value" element shape, so this is both simpler and dependency-free.
///
/// IMPORTANT: Edits here write directly to source .resx files on disk. Because
/// IStringLocalizer/ResourceManager cache satellite assemblies at process startup, changes made
/// through this tool do not take effect in any already-running application until that
/// application is rebuilt and restarted. The Localization Editor UI must surface this clearly.
/// </summary>
public class ResxLocalizationService
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ResxLocalizationService> _logger;

    // Known catalog locations across the solution. Each entry is a (DisplayName, Directory,
    // FileNamePrefix, BaseCultureCode) tuple. New modules/catalogs should be added here.
    // Paths are resolved relative to the repository root (three levels above the Admin project's
    // content root: frontend/BusinessAsUsual.Admin -> frontend -> repo root).
    private static readonly (string DisplayName, string RelativeDirectory, string FileNamePrefix, string BaseCultureCode)[] KnownCatalogs =
    {
        ("Main Shell (BusinessAsUsual.Web) - Shared Resources", "frontend/BusinessAsUsual.Web/Resources", "SharedResources", "en-US"),
        ("CRM.Web - Shared Resources", "services/CRM/CRM.Web/Resources", "SharedResources", "en-US"),
        ("Finance.Web - Shared Resources", "services/Finance/Finance.Web/Resources", "SharedResources", "en-US"),
        ("HR.Web - Shared Resources", "services/HR/HR.Web/Resources", "SharedResources", "en-US"),
        // HR.Web's ValidationMessages.resx has no culture suffix on its base file (it's the
        // neutral/default resource compiled directly into the main assembly, per .resx/satellite
        // assembly conventions - renaming it to ValidationMessages.en-US.resx would turn it into
        // an en-US-only satellite and break the fallback for any other/neutral culture). The
        // empty string BaseCultureCode below is a sentinel handled by GetCatalogs()/
        // GetCultureFilePath() to mean "base file has no culture suffix".
        ("HR.Web - Validation Messages", "services/HR/HR.Web/Resources", "ValidationMessages", ""),
        ("Shared UI (BusinessAsUsual.Shared.UI) - Shared Resources", "shared/BusinessAsUsual.Shared.UI/Resources", "SharedUIResources", "en-US"),
        ("Shared UI (BusinessAsUsual.Shared.UI) - MudBlazor Overrides", "shared/BusinessAsUsual.Shared.UI/Localization", "MudBlazorResources", "en-US"),
    };

    /// <summary>
    /// Full set of supported destination culture codes, matching the application's
    /// RequestLocalizationOptions.SupportedUICultures lists (en-US is intentionally excluded here
    /// since it is always the base/English catalog, not a translation target).
    /// </summary>
    public static readonly (string Code, string DisplayName)[] SupportedDestinationCultures =
    {
        ("en-GB", "English (United Kingdom)"),
        ("es", "Spanish"),
        ("fr", "French"),
        ("de", "German"),
        ("it", "Italian"),
        ("pt-BR", "Portuguese (Brazil)"),
        ("ja", "Japanese"),
        ("zh-CN", "Chinese (Simplified)"),
        ("ko", "Korean"),
    };

    public ResxLocalizationService(IWebHostEnvironment env, ILogger<ResxLocalizationService> logger)
    {
        _env = env;
        _logger = logger;
    }

    private string RepositoryRoot =>
        Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", ".."));

    /// <summary>
    /// Returns every known catalog that actually exists on disk (its base English .resx file is
    /// present). Missing catalogs are skipped with a warning rather than throwing, so a single
    /// moved/renamed module doesn't break the whole editor.
    /// </summary>
    public List<LocalizationCatalogInfo> GetCatalogs()
    {
        var results = new List<LocalizationCatalogInfo>();

        foreach (var known in KnownCatalogs)
        {
            var directory = Path.GetFullPath(Path.Combine(RepositoryRoot, known.RelativeDirectory));
            // An empty BaseCultureCode means the base/neutral .resx has no culture suffix at all
            // (e.g. "ValidationMessages.resx" rather than "ValidationMessages.en-US.resx").
            var baseFileName = string.IsNullOrEmpty(known.BaseCultureCode)
                ? $"{known.FileNamePrefix}.resx"
                : $"{known.FileNamePrefix}.{known.BaseCultureCode}.resx";
            var baseFilePath = Path.Combine(directory, baseFileName);

            if (!File.Exists(baseFilePath))
            {
                _logger.LogWarning(
                    "Localization catalog {DisplayName} base file not found at {Path}; skipping.",
                    known.DisplayName, baseFilePath);
                continue;
            }

            results.Add(new LocalizationCatalogInfo
            {
                Id = $"{known.FileNamePrefix}|{directory}",
                DisplayName = known.DisplayName,
                BaseFilePath = baseFilePath,
                BaseCultureCode = known.BaseCultureCode,
                Directory = directory,
                FileNamePrefix = known.FileNamePrefix,
            });
        }

        return results;
    }

    public LocalizationCatalogInfo? GetCatalog(string id)
    {
        return GetCatalogs().FirstOrDefault(c => c.Id == id);
    }

    /// <summary>
    /// Loads every English key/value pair from the catalog's base file, merged with any existing
    /// translated values for <paramref name="cultureCode"/>. Keys with no existing translation are
    /// still included (with an empty TranslatedValue) so they show up for translation.
    /// </summary>
    public List<LocalizationEntry> GetEntries(LocalizationCatalogInfo catalog, string cultureCode)
    {
        var englishValues = ReadResxValues(catalog.BaseFilePath);
        var targetPath = GetCultureFilePath(catalog, cultureCode);
        var translatedValues = File.Exists(targetPath)
            ? ReadResxValues(targetPath)
            : new Dictionary<string, string>();

        return englishValues
            .Select(kvp => new LocalizationEntry
            {
                Key = kvp.Key,
                EnglishValue = kvp.Value,
                TranslatedValue = translatedValues.TryGetValue(kvp.Key, out var translated) ? translated : string.Empty,
                HasTranslation = translatedValues.ContainsKey(kvp.Key),
            })
            .OrderBy(e => e.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string GetCultureFilePath(LocalizationCatalogInfo catalog, string cultureCode) =>
        Path.Combine(catalog.Directory, $"{catalog.FileNamePrefix}.{cultureCode}.resx");

    /// <summary>
    /// Saves the supplied key/value edits into the destination culture's .resx file. If the file
    /// does not exist yet (first translation for this culture/catalog), it is created with the
    /// standard .resx header. Existing entries not present in <paramref name="edits"/> are left
    /// untouched; entries with an empty value are removed so we don't persist blank translations.
    /// </summary>
    public void SaveEntries(LocalizationCatalogInfo catalog, string cultureCode, IEnumerable<(string Key, string Value)> edits)
    {
        var targetPath = GetCultureFilePath(catalog, cultureCode);

        XDocument doc;
        if (File.Exists(targetPath))
        {
            doc = XDocument.Load(targetPath, LoadOptions.PreserveWhitespace);
        }
        else
        {
            doc = CreateEmptyResxDocument();
        }

        var root = doc.Root ?? throw new InvalidOperationException($"'{targetPath}' is not a valid .resx file (missing root element).");

        foreach (var (key, value) in edits)
        {
            var existingDataElement = root.Elements("data")
                .FirstOrDefault(e => (string?)e.Attribute("name") == key);

            if (string.IsNullOrWhiteSpace(value))
            {
                // Remove blank translations rather than persisting empty strings, so the key
                // correctly falls back to English satellite-assembly resolution at runtime.
                existingDataElement?.Remove();
                continue;
            }

            if (existingDataElement is not null)
            {
                var valueElement = existingDataElement.Element("value");
                if (valueElement is null)
                {
                    valueElement = new XElement("value");
                    existingDataElement.Add(valueElement);
                }
                valueElement.Value = value;
            }
            else
            {
                root.Add(new XElement("data",
                    new XAttribute("name", key),
                    new XAttribute(XNamespace.Xml + "space", "preserve"),
                    new XElement("value", value)));
            }
        }

        Directory.CreateDirectory(catalog.Directory);

        var settings = new System.Xml.XmlWriterSettings
        {
            Indent = true,
            Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };

        using var writer = System.Xml.XmlWriter.Create(targetPath, settings);
        doc.Save(writer);

        _logger.LogInformation(
            "Saved {Count} localization edit(s) to {Path}.",
            edits.Count(), targetPath);
    }

    private static Dictionary<string, string> ReadResxValues(string path)
    {
        var doc = XDocument.Load(path, LoadOptions.PreserveWhitespace);
        var root = doc.Root ?? throw new InvalidOperationException($"'{path}' is not a valid .resx file (missing root element).");

        var result = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var dataElement in root.Elements("data"))
        {
            var name = (string?)dataElement.Attribute("name");
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            var value = dataElement.Element("value")?.Value ?? string.Empty;
            result[name] = value;
        }

        return result;
    }

    private static XDocument CreateEmptyResxDocument()
    {
        // Minimal valid .resx shell; matches the header Visual Studio generates, without the
        // full embedded XSD schema block (not required for the file to be read correctly by
        // ResourceManager/ResXResourceReader - the schema is purely documentation/tooling aid).
        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("root",
                new XElement("resheader", new XAttribute("name", "resmimetype"), new XElement("value", "text/microsoft-resx")),
                new XElement("resheader", new XAttribute("name", "version"), new XElement("value", "2.0")),
                new XElement("resheader", new XAttribute("name", "reader"), new XElement("value", "System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089")),
                new XElement("resheader", new XAttribute("name", "writer"), new XElement("value", "System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"))
            ));
    }
}
