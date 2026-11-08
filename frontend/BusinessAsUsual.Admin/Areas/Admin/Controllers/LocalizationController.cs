using BusinessAsUsual.Admin.Areas.Admin.Models;
using BusinessAsUsual.Admin.Attributes;
using BusinessAsUsual.Admin.Services.Localization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessAsUsual.Admin.Areas.Admin.Controllers
{
    /// <summary>
    /// Admin-only tool for authoring translations directly into the solution's .resx
    /// localization catalogs. Lets an operator pick a module/catalog and destination language,
    /// view the English baseline text alongside the current translation, page through large
    /// catalogs, and explicitly save changes to the source .resx file.
    ///
    /// IMPORTANT: Saving here writes directly to the source .resx file on disk. Because
    /// ResourceManager/satellite assemblies are cached at process startup, changes will not be
    /// visible in any running application (including this one, for its own UI strings) until the
    /// affected application is rebuilt and restarted.
    /// </summary>
    [Area("Admin")]
    [Route("admin/localization")]
    [AdminAuth]
    public class LocalizationController : Controller
    {
        private readonly ResxLocalizationService _service;

        public LocalizationController(ResxLocalizationService service)
        {
            _service = service;
        }

        [HttpGet("")]
        public IActionResult Index(string? catalogId, string? culture, int page = 1, string? search = null)
        {
            var model = BuildViewModel(catalogId, culture, page, search);
            return View(model);
        }

        /// <summary>
        /// Persists edited translations for the currently selected catalog/culture/page, then
        /// reloads the same page so the operator can keep translating. Requires the user to have
        /// explicitly checked the "Save to source file" confirmation checkbox in the form.
        /// </summary>
        [HttpPost("save")]
        [ValidateAntiForgeryToken]
        public IActionResult Save(
            string catalogId,
            string culture,
            int page,
            string? search,
            bool confirmSave,
            [FromForm] Dictionary<string, string> translations)
        {
            var catalog = _service.GetCatalog(catalogId);
            if (catalog is null)
            {
                return BadRequest("Unknown catalog.");
            }

            if (!confirmSave)
            {
                // Operator must explicitly confirm before we touch the source file.
                var unsavedModel = BuildViewModel(catalogId, culture, page, search);
                unsavedModel.SavedSuccessfully = false;
                ModelState.AddModelError(string.Empty, "You must check \"Save to source file\" to apply changes.");
                return View("Index", unsavedModel);
            }

            var edits = translations
                .Where(kvp => kvp.Key.StartsWith("entry_", StringComparison.Ordinal))
                .Select(kvp => (Key: kvp.Key["entry_".Length..], Value: kvp.Value ?? string.Empty));

            _service.SaveEntries(catalog, culture, edits);

            var savedModel = BuildViewModel(catalogId, culture, page, search);
            savedModel.SavedSuccessfully = true;
            return View("Index", savedModel);
        }

        private LocalizationEditorViewModel BuildViewModel(string? catalogId, string? culture, int page, string? search)
        {
            var catalogs = _service.GetCatalogs();
            var selectedCatalogId = catalogId ?? catalogs.FirstOrDefault()?.Id;
            var selectedCulture = string.IsNullOrWhiteSpace(culture)
                ? ResxLocalizationService.SupportedDestinationCultures.First().Code
                : culture;

            var model = new LocalizationEditorViewModel
            {
                Catalogs = catalogs,
                SelectedCatalogId = selectedCatalogId,
                SelectedCultureCode = selectedCulture,
                SearchText = search,
                Page = Math.Max(1, page),
            };

            var catalog = catalogs.FirstOrDefault(c => c.Id == selectedCatalogId);
            if (catalog is null)
            {
                return model;
            }

            var entries = _service.GetEntries(catalog, selectedCulture);

            if (!string.IsNullOrWhiteSpace(search))
            {
                entries = entries
                    .Where(e =>
                        e.Key.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        e.EnglishValue.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                        e.TranslatedValue.Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            model.TotalEntryCount = entries.Count;
            model.Entries = entries
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .ToList();

            return model;
        }
    }
}
