namespace BusinessAsUsual.Shared.UI.Resources;

/// <summary>
/// Marker class used as the generic type argument for <c>IStringLocalizer&lt;SharedUIResources&gt;</c>.
/// Resolves to the satellite resource files SharedUIResources.*.resx in this same folder/namespace
/// via SDK-default resource lookup (do not add a custom ResourcesPath or resource metadata; see
/// docs/localization/LOCALIZATION_PLAN.md for why that breaks lookup).
///
/// This catalog is intentionally self-contained and independent from any module's own
/// SharedResources, so that shared UI components (like <see cref="BusinessAsUsual.Shared.UI.Components.CustomDataGrid{TItem}"/>)
/// can be localized without creating a dependency from this shared project back into any
/// individual module's Web project.
/// </summary>
public class SharedUIResources
{
}
