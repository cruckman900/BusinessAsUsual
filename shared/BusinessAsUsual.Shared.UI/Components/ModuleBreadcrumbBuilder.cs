using BusinessAsUsual.Core.Modules;

namespace Platform.Web.Components.Shared;

/// <summary>
/// Builds the <see cref="PageBreadcrumb.BreadcrumbItem"/> tree for a module's dashboard page directly
/// from its <see cref="ModuleRegistryEntry"/>, so the breadcrumb submodule dropdown always matches the
/// module's dashboard cards and sidebar navigation (all three are generated from the same registry).
/// Replaces per-module *_SUBMODULES.md docs and hand-maintained breadcrumb lists.
/// </summary>
public static class ModuleBreadcrumbBuilder
{
    /// <summary>
    /// Builds a two-level breadcrumb: "Dashboard" followed by the module itself, with one submodule
    /// entry per dashboard-visible feature (using each feature's primary action route).
    /// </summary>
    /// <param name="registry">The module's registry definition.</param>
    /// <param name="dashboardHref">Href for the leading "Dashboard" crumb. Defaults to "/dashboard".</param>
    public static List<PageBreadcrumb.BreadcrumbItem> Build(ModuleRegistryEntry registry, string dashboardHref = "/dashboard")
    {
        return new List<PageBreadcrumb.BreadcrumbItem>
        {
            new() { Text = "Dashboard", Href = dashboardHref },
            new()
            {
                Text = registry.Name,
                Href = registry.Route,
                Icon = registry.Icon,
                SubModules = BuildSubModules(registry)
            }
        };
    }

    /// <summary>
    /// Builds a three-level breadcrumb for a report/analytics leaf page: "Dashboard", the module
    /// (with the usual submodule dropdown), and the report's own title as the final, non-clickable crumb.
    /// </summary>
    /// <param name="registry">The module's registry definition.</param>
    /// <param name="reportTitle">The title of the current report page (rendered as the trailing crumb).</param>
    /// <param name="dashboardHref">Href for the leading "Dashboard" crumb. Defaults to "/dashboard".</param>
    public static List<PageBreadcrumb.BreadcrumbItem> BuildForReport(ModuleRegistryEntry registry, string reportTitle, string dashboardHref = "/dashboard")
    {
        var items = Build(registry, dashboardHref);
        items.Add(new PageBreadcrumb.BreadcrumbItem { Text = reportTitle });
        return items;
    }

    /// <summary>
    /// Builds the submodule dropdown list for a module: one "{Module} Dashboard" entry followed by
    /// one entry per dashboard-visible feature (using each feature's primary action route/icon).
    /// </summary>
    public static List<PageBreadcrumb.SubModuleItem> BuildSubModules(ModuleRegistryEntry registry)
    {
        var items = new List<PageBreadcrumb.SubModuleItem>
        {
            new() { Text = $"{registry.Name} Dashboard", Href = registry.Route, Icon = MudBlazor.Icons.Material.Filled.Dashboard, Color = MudBlazor.Color.Default }
        };

        foreach (var feature in registry.Features.Where(f => f.ShowOnDashboard || f.ShowInNav))
        {
            var primaryAction = feature.Actions.FirstOrDefault(a => a.PrimaryCardAction)
                ?? feature.Actions.FirstOrDefault(a => a.Kind == ModuleActionKind.View)
                ?? feature.Actions.FirstOrDefault();

            items.Add(new PageBreadcrumb.SubModuleItem
            {
                Text = feature.Title,
                Href = primaryAction?.Route ?? registry.Route,
                Icon = feature.Icon ?? registry.Icon,
                Color = feature.CardColor
            });
        }

        return items;
    }
}
