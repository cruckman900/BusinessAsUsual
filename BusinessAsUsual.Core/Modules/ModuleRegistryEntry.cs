using MudBlazor;

namespace BusinessAsUsual.Core.Modules
{
    /// <summary>
    /// Single source of truth for a module's UI surface: sidebar navigation, dashboard cards,
    /// and breadcrumb submodules are all generated from this one declarative definition.
    /// Replaces the old pattern of separately maintaining ModuleCatalog.cs, GetFallbackModules(),
    /// hardcoded dashboard card grids, and *_SUBMODULES.md docs per module.
    /// </summary>
    public class ModuleRegistryEntry
    {
        /// <summary>Short routing key, e.g. "hr".</summary>
        public string Key { get; init; } = "";

        /// <summary>Display name, e.g. "Human Resources".</summary>
        public string Name { get; init; } = "";

        /// <summary>Material icon constant string for the module itself.</summary>
        public string Icon { get; init; } = "";

        /// <summary>Root route for the module, e.g. "/hr".</summary>
        public string Route { get; init; } = "";

        public string? Description { get; init; }

        /// <summary>Ordered list of features (conceptual submodules) in this module.</summary>
        public List<ModuleFeature> Features { get; init; } = new();
    }

    /// <summary>
    /// A conceptual submodule/feature (e.g. "Employees", "Departments"). Produces exactly one
    /// dashboard card and one nav entry (a MudNavGroup if it has 2+ actions, otherwise a flat MudNavLink).
    /// </summary>
    public class ModuleFeature
    {
        public string Key { get; init; } = "";
        public string Title { get; init; } = "";
        public string? Description { get; init; }
        public string? Icon { get; init; }

        /// <summary>
        /// Optional dashboard section header this feature's card should be grouped under (e.g. "My Learning",
        /// "Administration"). Features sharing the same <see cref="DashboardGroup"/> are rendered together
        /// beneath a single section heading, in the order the group is first encountered among
        /// <see cref="ModuleRegistryEntry.Features"/>. Leave null to render the card in an ungrouped section.
        /// </summary>
        public string? DashboardGroup { get; init; }

        /// <summary>Whether this feature should render as a dashboard card.</summary>
        public bool ShowOnDashboard { get; init; } = true;

        /// <summary>Whether this feature should render in the sidebar nav tree.</summary>
        public bool ShowInNav { get; init; } = true;

        /// <summary>
        /// Optional key identifying a live stat to display on this feature's dashboard card chip
        /// (e.g. "TotalEmployees", "ActiveApplicants"). The registry only declares that a stat belongs
        /// here; each module's dashboard component resolves the key to an actual value/label via its
        /// own data-loading code (e.g. a Dictionary&lt;string, Func&lt;Task&lt;(int Value, string Label)&gt;&gt;&gt;
        /// of stat providers). Leave null if the card has no live stat chip.
        /// </summary>
        public string? StatKey { get; init; }

        /// <summary>
        /// Suffix shown after the live stat value in the dashboard card chip (e.g. "Active", "Departments").
        /// Only used when <see cref="StatKey"/> is set. Defaults to the feature's own title if not set.
        /// </summary>
        public string? StatSuffix { get; init; }

        /// <summary>MudBlazor <see cref="Color"/> used for the card's icon and stat chip. Defaults to Primary.</summary>
        public Color CardColor { get; init; } = Color.Primary;

        /// <summary>
        /// Label for the dashboard card's primary button. Defaults to "View {Title} →" when not set.
        /// </summary>
        public string? CardButtonLabel { get; init; }

        public bool ExpandedByDefault { get; init; }

        /// <summary>
        /// One or more actions for this feature (e.g. "All Employees" = View, "Add Employee" = Create).
        /// Each action becomes its own nav menu item. The dashboard card's primary button uses the
        /// first action flagged PrimaryCardAction (or the first View action, or the first action).
        /// </summary>
        public List<ModuleAction> Actions { get; init; } = new();
    }

    public enum ModuleActionKind
    {
        View,
        Create,
        Edit,
        Report,
        Settings
    }

    public class ModuleAction
    {
        public string Label { get; init; } = "";
        public string Route { get; init; } = "";
        public string? Icon { get; init; }
        public ModuleActionKind Kind { get; init; } = ModuleActionKind.View;
        public bool Disabled { get; init; }
        public bool PrimaryCardAction { get; init; }
    }
}
