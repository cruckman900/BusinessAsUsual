using Microsoft.Extensions.Localization;
using MudBlazor;

namespace BusinessAsUsual.Shared.UI.Localization;

/// <summary>
/// Overrides MudBlazor's built-in component text (grid pager, filter operators, column menu, etc.)
/// so that it follows the application's explicitly selected UI culture (the .AspNetCore.Culture cookie),
/// instead of whatever language MudBlazor would otherwise fall back to.
///
/// This is intentionally independent of the user's geographic location: a user who has selected
/// zh-CN while physically located in the US will see Chinese text here, driven purely by
/// CultureInfo.CurrentUICulture, which the request localization middleware sets from the cookie.
/// </summary>
public class BauMudLocalizer : MudLocalizer
{
    private readonly IStringLocalizer<MudBlazorResources> _localizer;

    public BauMudLocalizer(IStringLocalizer<MudBlazorResources> localizer)
    {
        _localizer = localizer;
    }

    public override LocalizedString this[string key]
    {
        get
        {
            // NOTE: MudBlazor's own components call Localizer[key] with MudBlazor's internal
            // abstract resource key names (e.g. "MudDataGridPager_RowsPerPage",
            // "MudNavGroup_ToggleExpand"), not literal English display text. These keys were
            // extracted at runtime from MudBlazor's own embedded manifest resource
            // ("MudBlazor.Resources.LanguageResource.resources") via ResourceManager, and our
            // MudBlazorResources.*.resx catalogs use that same key convention so lookups match.
            var result = _localizer[key];

            // If we don't have an explicit translation for this MudBlazor string in the current
            // UI culture, fall back to MudBlazor's own default (English) via the base implementation,
            // which simply echoes the key back as the value.
            if (result.ResourceNotFound)
            {
                return base[key];
            }

            return result;
        }
    }
}
