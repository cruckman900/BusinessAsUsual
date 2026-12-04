# Module Registry & Navigation/Breadcrumb Skill

> **Purpose:** This is the playbook for extending the declarative module-registry architecture
> (built for HR) to other modules (Sales, Finance, CRM, Inventory, Services, LearningManagement).
> Read this before touching sidebar nav, dashboard cards, or breadcrumbs for any module.

> **Tooling note (AI assistant sessions):** Some large C# files in this repo (notably
> `ModuleDiscoveryService.cs`, which is 700+ lines) have repeatedly caused the file-reading tool
> to get stuck returning only the first ~124 lines no matter how many times it's re-requested,
> with no way to page forward. If an assistant hits this wall — or any other tool limitation
> where a file's full contents can't be retrieved — the fastest path forward is to simply ask the
> user to paste the file contents directly into the conversation instead of repeatedly retrying
> the same tool call. Don't burn turns re-attempting a read that has already failed twice.

## 1. The Core Idea

Each module has **one** declarative `ModuleRegistryEntry` that is the single source of truth for:

- Sidebar navigation tree (shell nav)
- Dashboard card grid (module Home page)
- Breadcrumb trail + submodule dropdown menu (every page, including report/analytics pages)

Instead of maintaining three separate hand-written lists (sidebar nav, dashboard cards,
breadcrumb `SubModules`), you maintain **one** registry object and three thin consumers render
from it. This eliminates drift between "what shows in the sidebar" vs. "what shows on the
dashboard" vs. "what shows in the breadcrumb dropdown."

HR is the first (and so far only) fully-migrated module. Use `HRModuleRegistry` as the reference
implementation for every step below.

## 2. Key Types & Files

| Concern | Type / File |
|---|---|
| Registry model | `BusinessAsUsual.Core/Modules/ModuleRegistryEntry.cs` — `ModuleRegistryEntry`, `ModuleFeature`, `ModuleAction`, `ModuleActionKind` |
| Per-module registry | `BusinessAsUsual.Core/Modules/Registries/{Module}ModuleRegistry.cs` (e.g. `HRModuleRegistry.cs`) |
| Sidebar nav builder | `frontend/BusinessAsUsual.Web/Services/ModuleDiscoveryService.cs` — `BuildNavigationItemsFromRegistry` |
| Breadcrumb model + UI | `shared/BusinessAsUsual.Shared.UI/Components/PageBreadcrumb.razor` (namespace: `Platform.Web.Components.Shared`, kept for compatibility) |
| Breadcrumb builder | `shared/BusinessAsUsual.Shared.UI/Components/ModuleBreadcrumbBuilder.cs` (same namespace) |
| Generic report header | `shared/BusinessAsUsual.Shared.UI/Components/ModuleReportHeader.razor` |
| Module-specific report header wrapper | e.g. `services/HR/HR.Web/Components/Shared/ReportHeader.razor` |

**Important:** `PageBreadcrumb` and `ModuleBreadcrumbBuilder` live in `BusinessAsUsual.Shared.UI`
(not `Platform.Web`) specifically so that shared, generic components like `ModuleReportHeader`
(also in `Shared.UI`) can depend on them without a circular project reference (`Platform.Web`
already references `Shared.UI`). Their namespace was deliberately kept as
`Platform.Web.Components.Shared` so none of the dozens of existing `@using Platform.Web.Components.Shared`
statements across HR.Web/Platform.Web needed to change when they moved.

## 3. The `ModuleRegistryEntry` Model

```csharp
public class ModuleRegistryEntry
{
	public string Key { get; init; }          // e.g. "hr"
	public string Name { get; init; }         // e.g. "HR"
	public string Icon { get; init; }         // MudBlazor Icons.Material.Filled.X
	public string Route { get; init; }        // e.g. "/hr"
	public string? Description { get; init; }
	public List<ModuleFeature> Features { get; init; } = new();
}

public class ModuleFeature
{
	public string Key { get; init; }
	public string Title { get; init; }
	public string? Description { get; init; }
	public string? Icon { get; init; }
	public bool ShowOnDashboard { get; init; } = true;  // renders a dashboard card
	public bool ShowInNav { get; init; } = true;         // renders in sidebar nav tree
	public string? StatKey { get; init; }                // resolved by the module's own stat-provider dictionary
	public string? StatSuffix { get; init; }
	public Color CardColor { get; init; } = Color.Primary;
	public string? CardButtonLabel { get; init; }
	public bool ExpandedByDefault { get; init; }
	public List<ModuleAction> Actions { get; init; } = new();
}

public enum ModuleActionKind { View, Create, Edit, Report, Settings }

public class ModuleAction
{
	public string Label { get; init; }
	public string Route { get; init; }
	public string? Icon { get; init; }
	public ModuleActionKind Kind { get; init; } = ModuleActionKind.View;
	public bool Disabled { get; init; }
	public bool PrimaryCardAction { get; init; }   // marks the action used as the dashboard card's primary button + breadcrumb submodule link
}
```

Rules of thumb:
- One `ModuleFeature` per conceptual submodule (e.g. "Employees", "Departments", "Recruiting").
- A feature with 2+ actions becomes a `MudNavGroup` in the sidebar; with 1 action it becomes a
  flat `MudNavLink`.
- `ShowOnDashboard = false` hides a feature from the dashboard card grid (and from the breadcrumb
  submodule dropdown) while still allowing `ShowInNav = true` to keep it in the sidebar (used for
  "Settings"-type features in HR).
- The "primary" action/route for a feature (used by the dashboard card button and breadcrumb
  submodule link) is resolved as:
  `Actions.FirstOrDefault(a => a.PrimaryCardAction) ?? Actions.FirstOrDefault(a => a.Kind == ModuleActionKind.View) ?? Actions.FirstOrDefault()`.
- Icon fallback chain used throughout (nav, cards, breadcrumbs): `action.Icon ?? feature.Icon ?? registry.Icon`.

## 4. Step-by-Step: Migrating a New Module (e.g. Sales)

### Step 1 — Create the registry
Add `BusinessAsUsual.Core/Modules/Registries/SalesModuleRegistry.cs` modeled on
`HRModuleRegistry.cs`:

```csharp
public static class SalesModuleRegistry
{
	public static ModuleRegistryEntry Definition => new()
	{
		Key = "sales",
		Name = "Sales",
		Icon = Icons.Material.Filled.PointOfSale,
		Route = "/sales",
		Description = "...",
		Features = new List<ModuleFeature>
		{
			new()
			{
				Key = "quotes",
				Title = "Quotes",
				Icon = Icons.Material.Filled.RequestQuote,
				StatKey = "TotalQuotes",
				CardColor = Color.Primary,
				Actions = new()
				{
					new() { Label = "All Quotes", Route = "/sales/quotes", Kind = ModuleActionKind.View, PrimaryCardAction = true },
					new() { Label = "New Quote", Route = "/sales/quotes/new", Kind = ModuleActionKind.Create }
				}
			},
			// ...one ModuleFeature per submodule
		}
	};
}
```

### Step 2 — Wire the module's dashboard Home page
Replace the hardcoded card grid with a loop over the registry (see HR's `Home.razor`):

```razor
@foreach (var feature in SalesModuleRegistry.Definition.Features.Where(f => f.ShowOnDashboard))
{
	var primaryAction = feature.Actions.FirstOrDefault(a => a.PrimaryCardAction)
		?? feature.Actions.FirstOrDefault(a => a.Kind == ModuleActionKind.View)
		?? feature.Actions.FirstOrDefault();
	// render MudCard using feature.Title/Description/Icon/CardColor/CardButtonLabel
	// and the live stat via feature.StatKey -> your own _statValues dictionary
}
```

### Step 3 — Wire sidebar navigation
`ModuleDiscoveryService.BuildNavigationItemsFromRegistry` (in `BusinessAsUsual.Web`) already
generically converts **any** `ModuleRegistryEntry` into nav tree items — it is not HR-specific.
Find where it's invoked for HR (`ApplyModuleRegistryOverrides` / the module dispatch list) and add
the equivalent call for `SalesModuleRegistry.Definition`. No new nav-rendering code should be
required — only registering the new registry instance alongside HR's.

### Step 4 — Wire breadcrumbs on every page
For dashboard/hub pages, replace hand-rolled `_breadcrumbItems` with:

```csharp
private List<PageBreadcrumb.BreadcrumbItem> _breadcrumbItems =>
	ModuleBreadcrumbBuilder.Build(SalesModuleRegistry.Definition);
```

Add `@using BusinessAsUsual.Core.Modules.Registries` and `@using Platform.Web.Components.Shared`
to the page (or rely on `_Imports.razor` if already present).

If a page needs inline action buttons (Export, Add, etc.), put them in `PageBreadcrumb`'s own
`Actions` slot so they render **in the same row** as the breadcrumb — do not render a separate
action row elsewhere on the page:

```razor
<PageBreadcrumb Items="_breadcrumbItems">
	<Actions>
		<MudButton ...>Add Quote</MudButton>
	</Actions>
</PageBreadcrumb>
```

### Step 5 — Wire report/analytics pages
For report-style pages (the ones with summary cards + charts/tables, not CRUD grids), **prefer
calling the generic `ModuleReportHeader` directly** from the report page rather than creating a
module-specific wrapper:

```razor
<ModuleReportHeader Module="SalesModuleRegistry.Definition"
                     Title="Sales Performance"
                     Subtitle="..."
                     Icon="@Icons.Material.Filled.TrendingUp">
    <Actions>
        <MudButton ...>Export</MudButton>
    </Actions>
</ModuleReportHeader>
```

Only create a thin module-specific `ReportHeader.razor` wrapper (mirroring HR's, shown below) when
a module's report pages need something **structurally different** from the generic component
(e.g. extra parameters, different default `ShowActions` behavior, a fixed `Icon` default baked in
for every report page in that module). HR's wrapper exists because it predates/was explicitly
built as HR's convention — it is a valid pattern to reuse, but it is not mandatory boilerplate to
recreate for every module. Don't create one "just to match the pattern"; call `ModuleReportHeader`
directly until a real structural need appears, e.g.
`services/Sales/Sales.Web/Components/Shared/ReportHeader.razor`:

```razor
@using BusinessAsUsual.Core.Modules.Registries

<ModuleReportHeader Module="SalesModuleRegistry.Definition"
					 Title="@Title"
					 Subtitle="@Subtitle"
					 Icon="@Icon"
					 ShowActions="@ShowActions">
	<Actions>
		@Actions
	</Actions>
</ModuleReportHeader>

@code {
	[Parameter] public string Title { get; set; } = string.Empty;
	[Parameter] public string Subtitle { get; set; } = string.Empty;
	[Parameter] public string Icon { get; set; } = Icons.Material.Filled.Assessment;
	[Parameter] public bool ShowActions { get; set; } = true;
	[Parameter] public RenderFragment? Actions { get; set; }
}
```

Then use it in report pages exactly like a CRUD page would use `ReportHeader`:

```razor
<ReportHeader Title="Sales Performance" Subtitle="..." Icon="@Icons.Material.Filled.TrendingUp">
	<Actions>
		<MudButton ...>Export</MudButton>
	</Actions>
</ReportHeader>
```

`ModuleReportHeader` (generic, in `Shared.UI`) internally renders
`PageBreadcrumb` via `ModuleBreadcrumbBuilder.BuildForReport(Module, Title, DashboardHref)` and puts
`Actions` into `PageBreadcrumb`'s `Actions` slot — so report pages automatically get the same
breadcrumb dropdown + inline action-button placement as every other page. **Do not** re-implement a
static `Dashboard / Module / Reports / Title` text trail per module — always go through
`ModuleReportHeader`.

Requires the module's web project (`Sales.Web.csproj` etc.) to reference:
- `BusinessAsUsual.Core` (for the registry types)
- `BusinessAsUsual.Shared.UI` (for `ModuleReportHeader`, `PageBreadcrumb`, `ModuleBreadcrumbBuilder`)

### Step 6 — Build & verify
- Build the solution.
- Spot-check: dashboard cards match sidebar nav match breadcrumb submodule dropdown (all three
  should show/hide the same set of features, since they all read `ShowOnDashboard`/`ShowInNav`
  from the same registry).
- Spot-check report pages: breadcrumb dropdown present, action buttons appear inline with the
  breadcrumb (not in a separate row near the title).

## 5. Common Pitfalls (lessons learned from the HR migration)

1. **Don't hardcode module identity in a "shared" component.** The first draft of
   `ModuleReportHeader` lived in HR.Web and hardcoded `"HR"` / `/hr`. It was moved to
   `BusinessAsUsual.Shared.UI` and parameterized with `ModuleRegistryEntry Module` so any module
   can use it.
2. **Watch for circular project references** when deciding where a "generic" component should
   live. `Platform.Web` → `Shared.UI` already existed, so anything meant to be used *by*
   `Platform.Web`-adjacent generic components (like `ModuleReportHeader`) had to live in
   `Shared.UI`, not `Platform.Web`.
3. **Action-button placement must go through `PageBreadcrumb.Actions`, not a separate row.**
   `PageBreadcrumb` renders `Items` and `Actions` in the same flex row. If a component (like the
   first draft of `ModuleReportHeader`) renders its own actions row elsewhere, buttons end up in a
   different position than on CRUD pages (e.g. `EmployeeList.razor`), which is visually
   inconsistent.
4. **Hub pages vs. report pages are different patterns.** Hub pages (`RecruitingHub.razor`,
   `TrainingHub.razor`, `HRAdministrationHub.razor`) use `PageBreadcrumb` directly with
   `ModuleBreadcrumbBuilder.Build(...)`. Report/analytics pages (`Compensation.razor`,
   `Headcount.razor`, etc.) use the module's `ReportHeader` wrapper, which internally uses
   `ModuleReportHeader` → `PageBreadcrumb` + `ModuleBreadcrumbBuilder.BuildForReport(...)`. Make
   sure you pick the right one per page type.
5. **Keep the namespace `Platform.Web.Components.Shared` for `PageBreadcrumb`/`ModuleBreadcrumbBuilder`**
   even though the files physically live in `Shared.UI` now — changing the namespace would require
   touching every page that already does `@using Platform.Web.Components.Shared`.
6. **Don't duplicate `STANDARDIZED_BREADCRUMB_SUBMODULES.md`-style docs per module.** That
   hand-maintained breadcrumb doc pattern is exactly what this registry architecture replaces. If
   you find yourself writing a new one for Sales/Finance/etc., stop — wire the registry instead.

## 6. Stage: Reconciling Registry Routes/Text With Existing Hand-Built Pages (CRM lessons)

When migrating a module that already has hand-built pages (hub pages, localized dashboards, etc.),
reconcile the registry against what already exists rather than assuming HR's exact shape applies
verbatim. Lessons from the CRM migration:

1. **Hub pages can be a feature's primary action.** CRM already had `LeadsHub.razor`
   (`/crm/leads-hub`) and `OpportunitiesHub.razor` (`/crm/opportunities-hub`) — sub-navigation
   landing pages that themselves link onward to the real list/create/feature pages. Rather than
   bypassing these hubs, the `leads`/`opportunities` `ModuleFeature`s' first action (the
   `PrimaryCardAction`) points at the hub route, with the hub's own links (`All Leads`,
   `Add Lead`, `Lead Scoring`, etc.) added as the feature's secondary `ModuleAction`s. This keeps
   the dashboard card button, sidebar nav, and breadcrumb submodule link all landing on the hub —
   exactly where the old hardcoded dashboard card pointed — instead of silently changing existing
   navigation behavior. Not every feature needs a hub; features without one (e.g. `customers`)
   just route straight to their list/CRUD page as usual.
2. **Always verify action routes against the real `@page` directives** before trusting a
   first-draft registry. A first pass at `CrmModuleRegistry` used guessed routes
   (`/crm/leads/new`, `/crm/opportunities/new`) that didn't match the actual pages
   (`/crm/leads/create`, `/crm/opportunities/create`). Cross-check every `ModuleAction.Route`
   against the target page's `@page` directive(s) — don't assume a naming convention holds across
   every feature.
3. **Registry text (`Title`/`Description`) is not always the dashboard card's text source.** HR's
   registry text is the literal, unlocalized card text because HR's dashboard isn't localized. A
   module that already uses `IStringLocalizer<SharedResources>` for its dashboard (like CRM) should
   **keep using `@Localizer[...]` for card title/description/chip/button text** and use the
   registry only for routing, icons, colors, stat keys, nav, and breadcrumbs. Do this via a small
   `featureKey -> localization keys` mapping function in the dashboard page's `@code` block (see
   CRM's `Dashboard.razor` `GetCardInfo(featureKey)` for the pattern), rather than switching the
   module to the registry's hardcoded English strings and losing localization.
4. **Hub/list/CRUD pages need `ModuleBreadcrumbBuilder.Build(registry, leafTitle)` with a leaf
   title, not just `Build(registry)`.** `Build` only produces `Dashboard > Module` (plus the
   submodule dropdown) unless you pass the page's own title as the optional `leafTitle` parameter —
   without it, every leaf page's breadcrumb dead-ends at the module crumb instead of showing the
   current page (e.g. "Leads", "Pipeline"). Always pass `leafTitle` (typically
   `Localizer["SomePage_Title"].Value`) for any page that isn't the module's own dashboard/hub.
5. **Create/Edit detail pages (forms) need one more level than report pages: use
   `ModuleBreadcrumbBuilder.BuildForDetail(registry, listTitle, listHref, leafTitle)`, not
   `BuildForReport`.** A detail/form page that hangs off a list page (e.g. `CustomerDetail.razor`
   under `/crm/customers`, `LeadForm.razor` under `/crm/leads`) needs a 4-level trail:
   `Dashboard > Module > {list page, clickable} > Create/Edit {leaf}`. `BuildForReport` only builds
   3 levels (`Dashboard > Module > leaf`) and omits the clickable list-page crumb, which is what
   HR's `EmployeeForm.razor` hand-rolls today. `BuildForDetail` is the generic, registry-driven
   equivalent of that HR pattern — use it for every module's create/edit pages instead of
   hand-rolling a static 4-item list or reaching for `BuildForReport`.

## 7. Checklist for Each New Module

- [ ] `{Module}ModuleRegistry.cs` created in `BusinessAsUsual.Core/Modules/Registries/`
- [ ] Module's `Home.razor` (or dashboard page) renders cards from `Features.Where(f => f.ShowOnDashboard)`
- [ ] Sidebar nav wired via `ModuleDiscoveryService.BuildNavigationItemsFromRegistry` for this registry
- [ ] All hub/list/CRUD pages use `PageBreadcrumb` + `ModuleBreadcrumbBuilder.Build(registry, leafTitle)` (with a leaf title; no hand-written `_breadcrumbItems`)
- [ ] All create/edit detail pages use `ModuleBreadcrumbBuilder.BuildForDetail(registry, listTitle, listHref, leafTitle)` (not a hand-rolled 4-item list, not `BuildForReport`)
- [ ] Pages with action buttons put them in `PageBreadcrumb`'s `Actions` slot
- [ ] Report/analytics pages call `ModuleReportHeader` directly (passing `Module="{Module}ModuleRegistry.Definition"`) unless a real structural difference requires a thin module-specific wrapper — don't create a wrapper "just to match HR's pattern"
- [ ] Module's `.csproj` has explicit `ProjectReference`s to **both** `BusinessAsUsual.Core` and `BusinessAsUsual.Shared.UI` (don't rely on a transitive reference through `Shared.UI`)
- [ ] If the module ships a `Dockerfile`, its `COPY` steps for cached restore/build already include the `BusinessAsUsual.Core` and `BusinessAsUsual.Shared.UI` project directories — verify this whenever a new direct `ProjectReference` is added, since a missing `COPY` line will fail the Docker build even though a local `dotnet build` succeeds
- [ ] Build passes; dashboard/nav/breadcrumb feature sets match; report page breadcrumbs show the dropdown and inline action buttons
