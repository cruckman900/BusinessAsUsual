using BusinessAsUsual.Admin.Services.Localization;

namespace BusinessAsUsual.Admin.Areas.Admin.Models;

/// <summary>
/// View model backing the Localization Editor page: module/catalog + destination language
/// selectors, the current page of English/translation rows, and paging metadata.
/// </summary>
public class LocalizationEditorViewModel
{
    public required List<LocalizationCatalogInfo> Catalogs { get; init; }

    public string? SelectedCatalogId { get; set; }

    public string SelectedCultureCode { get; set; } = "fr";

    public List<LocalizationEntry> Entries { get; set; } = new();

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 25;

    public int TotalEntryCount { get; set; }

    public int TotalPages => TotalEntryCount == 0 ? 1 : (int)Math.Ceiling(TotalEntryCount / (double)PageSize);

    public string? SearchText { get; set; }

    public bool SavedSuccessfully { get; set; }
}
