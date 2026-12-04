# Module Catalog - Unified Reference

> **⚠️ SUPERSEDED (partially):** This document originally described the first consolidation pass
> (merging `ModuleCatalog.cs` with `ModuleDiscoveryService.GetFallbackModules()`). A second, more
> recent overhaul has since introduced `ModuleRegistryEntry` — a single declarative definition per
> module (under `BusinessAsUsual.Core/Modules/Registries/*ModuleRegistry.cs`) that now drives
> dashboard cards, sidebar navigation, **and** breadcrumbs simultaneously for each migrated module.
> See **["Current Architecture: ModuleRegistryEntry"](#current-architecture-moduleregistryentry)**
> below for the authoritative, up-to-date system. The sections further down describing
> `ModuleCatalog.cs`/`GetFallbackModules()` are kept for historical context and because the shell's
> top-level module list (`ModuleDiscoveryService`) has **not yet** been migrated to read from the
> new registries — until that bridge is built, both systems coexist.

## Purpose
This document provides a single source of truth for all modules in the BusinessAsUsual platform.
Historically it merged:
- **ModuleCatalog.cs** (conceptual groups/submodules)
- **ModuleDiscoveryService.GetFallbackModules()** (runtime navigation with icons/routes)

**Authority (legacy)**: GetFallbackModules supersedes ModuleCatalog when conflicts exist.
**Authority (current)**: A module's `*ModuleRegistry.Definition` (`ModuleRegistryEntry`) supersedes
both of the above once that module has been migrated to the new system.

---

## Current Architecture: `ModuleRegistryEntry`

### Why this exists

Assembling a single module's UI used to mean touching several unrelated places at once: a
hardcoded dashboard card grid hand-written in each module's `Home`/`Index` Razor page, a separate
hand-maintained `GetFallbackModules()` entry describing the same navigation in a different shape,
a hand-maintained breadcrumb/submodule list (sometimes split into its own `*_SUBMODULES.md` doc),
and sidebar nav items defined yet again. Any feature add/rename/re-route required updating all of
these by hand with no compiler enforcement that they stayed in sync. **One declarative
`ModuleRegistryEntry` per module now drives dashboard cards, sidebar navigation, and breadcrumbs
simultaneously.**

### The type

Defined in `BusinessAsUsual.Core/Modules/ModuleRegistryEntry.cs`:

```csharp
public class ModuleRegistryEntry
{
    public string Key { get; init; }            // routing key, e.g. "hr", "crm", "lms"
    public string Name { get; init; }            // display name, e.g. "Human Resources"
    public string Icon { get; init; }            // MudBlazor Icons.Material.Filled.* constant
    public string Route { get; init; }            // module root route, e.g. "/hr"
    public string? Description { get; init; }
    public List<ModuleFeature> Features { get; init; }   // ordered "submodules"
}

public class ModuleFeature
{
    public string Key { get; init; }
    public string Title { get; init; }
    public string? Description { get; init; }
    public string? Icon { get; init; }
    public bool ShowOnDashboard { get; init; } = true;   // render a dashboard card?
    public bool ShowInNav { get; init; } = true;         // render in the sidebar nav tree?
    public string? DashboardGroup { get; init; }          // optional dashboard section header, e.g. "My Learning";
                                                            // null groups render under an "Other" bucket so nothing
                                                            // is silently dropped (see LMS below for the first user)
    public string? StatKey { get; init; }                 // live-stat chip lookup key
    public string? StatSuffix { get; init; }
    public Color CardColor { get; init; } = Color.Primary;
    public string? CardButtonLabel { get; init; }
    public bool ExpandedByDefault { get; init; }
    public List<ModuleAction> Actions { get; init; }
}

public enum ModuleActionKind { View, Create, Edit, Report, Settings }

public class ModuleAction
{
    public string Label { get; init; }
    public string Route { get; init; }
    public string? Icon { get; init; }
    public ModuleActionKind Kind { get; init; } = ModuleActionKind.View;
    public bool Disabled { get; init; }
    public bool PrimaryCardAction { get; init; }   // which action backs the card's main button
}
```

Each `ModuleFeature` produces exactly one dashboard card and one nav entry (a `MudNavGroup` if it
has 2+ actions, otherwise a flat `MudNavLink`).

### Registries that exist today

| Registry | Key | File |
|---|---|---|
| HR | `hr` | `BusinessAsUsual.Core/Modules/Registries/HRModuleRegistry.cs` |
| CRM | `crm` | `BusinessAsUsual.Core/Modules/Registries/CrmModuleRegistry.cs` |
| Finance | `finance` | `BusinessAsUsual.Core/Modules/Registries/FinanceModuleRegistry.cs` |
| Inventory | `inventory` | `BusinessAsUsual.Core/Modules/Registries/InventoryModuleRegistry.cs` |
| Platform | — | `BusinessAsUsual.Core/Modules/Registries/PlatformModuleRegistry.cs` |
| LMS | `lms` | `BusinessAsUsual.Core/Modules/Registries/LMSModuleRegistry.cs` — **migrated** (see [§ LMS Migration — True Account](#lms-migration--true-account) below). |

### How one `Definition` drives three UI surfaces

**1. Dashboard cards.** A module's own dashboard page (e.g.
`services/HR/HR.Web/Components/Pages/Home.razor`) loops directly over
`Definition.Features.Where(f => f.ShowOnDashboard)` to render one `MudCard` per feature — no
hardcoded card markup per feature. The card's primary button resolves from `Actions` in priority
order: `PrimaryCardAction` flag → first `View` action → first action. Live stat values are **not**
part of the registry (it is purely declarative); each `StatKey` is just a lookup key that the
page's code-behind resolves once in `OnInitializedAsync()` into a `Dictionary<string, int>
_statValues`, e.g. `_statValues["TotalEmployees"] = employees.Count();`. Adding a new feature with
a `StatKey` therefore gets a live stat chip automatically once the page populates that key — no
markup changes required.

**2. Breadcrumbs.** `shared/BusinessAsUsual.Shared.UI/Components/ModuleBreadcrumbBuilder.cs`
(`Platform.Web.Components.Shared.ModuleBreadcrumbBuilder`) builds the `PageBreadcrumb` tree
directly from the same `ModuleRegistryEntry`, so the breadcrumb submodule dropdown always matches
the dashboard cards:
```csharp
private List<PageBreadcrumb.BreadcrumbItem> _breadcrumbItems =
    ModuleBreadcrumbBuilder.Build(HRModuleRegistry.Definition);
```
Available methods: `Build(registry, leafTitle?, dashboardHref?)`,
`BuildForReport(registry, reportTitle, dashboardHref?)`,
`BuildForDetail(registry, listTitle, listHref, leafTitle, dashboardHref?)`, and the lower-level
`BuildSubModules(registry)`.

**3. Sidebar navigation.** Each `ModuleFeature` with `ShowInNav = true` becomes one sidebar entry,
using the same `Features` list filtered on a different flag than the dashboard card loop.

---

## Dashboard Page Standard

Every module dashboard should look and behave the same way so users build muscle memory across
modules. This was formalized by comparing the Inventory dashboard (the reference implementation)
against the LMS dashboard, and bringing LMS into alignment (see
[§ LMS Migration — True Account](#lms-migration--true-account) below). **New modules should follow
this structure from day one; existing modules should be brought into alignment opportunistically.**

A module dashboard page (`@page "/{module}"`) renders, top to bottom:

1. **Breadcrumb** — `<PageBreadcrumb Items="_breadcrumbItems" />` built from
   `ModuleBreadcrumbBuilder.Build(Definition)`.
2. **Title + subtitle** — `MudText Typo.h4` with the module icon, then a one-line `body1`
   description.
3. **Quick Stats row** — a `MudGrid` of `MudPaper`/`MudCard` tiles (one stat value + label each),
   typically 4 across (`xs=12 sm=6 md=3`). Loaded from the module's own services/repositories.
4. **Feature/submodule cards** — driven by `Definition.Features.Where(f => f.ShowOnDashboard)`,
   optionally grouped by `DashboardGroup` with a `Typo.h5` section header per group. **Card shape
   is fixed:**
   - `MudCard` with `Class="mud-card-hover d-flex flex-column" Style="height: 100%;"`
   - `MudCardContent Class="text-center pa-6 flex-grow-1"` containing, centered, in order:
     1. `MudIcon` (`Size.Large`, colored via `feature.CardColor`, `Class="mb-4"`)
     2. `MudText Typo.h6` — the feature/submodule title
     3. `MudText Typo.body2 Color.Secondary` — a short blurb/description (secondary actions can
        live here too, if a feature ever needs more than one link)
     4. optional `MudChip` showing a live stat (`StatKey`/`StatSuffix`), if the feature has one
   - `MudCardActions` containing a single
     `MudButton Variant="Variant.Text" Color="Color.Primary" FullWidth="true"` linking to the
     feature's primary action route, labeled via `feature.CardButtonLabel ?? "View {Title}"`
   - Grid breakpoints: `xs="12" sm="6" md="4" lg="3"` (4-across on large screens, matching
     Inventory)
5. **Quick Actions** card — a `MudCard` with a list of `MudButton Variant="Variant.Text"`
   shortcuts (`StartIcon`, `FullWidth`, `Class="justify-start"`) to the most common actions in the
   module.
6. **Alerts & Notifications** card — a `MudCard` showing contextual `MudAlert`s (warnings for
   things needing attention, a success alert when everything is healthy). Quick Actions and
   Alerts & Notifications sit side-by-side (`md="6"` each) in one `MudGrid`.
7. **About `{Module}` Module** — a `MudPaper` (left column, `md="8"`) with an `Info` icon header, a
   short paragraph, and a `MudList` of the module's key capabilities (one `MudListItem` per
   capability, bolded label + short description).
8. **Module Info** — a `MudPaper` (right column, `md="4"`) with a `Settings` icon header and a
   `MudStack` of key/value rows: Module ID (the registry `Key`), Version, Mobile Support, Status
   (and, where relevant, API/Web UI ports). Sections 7 and 8 are always presented together in one
   `MudGrid`, in that left/right split.
9. A shared `.mud-card-hover` style block (hover lift + shadow) at the bottom of the page,
   identical across modules.

This structure is implemented today in
`services/Inventory/Inventory.Web/Components/Pages/Dashboard.razor` (reference) and
`services/LearningManagement/LMS.Web/Components/Pages/Dashboard.razor` (brought into alignment).

---

## LMS Migration — True Account

This section documents exactly what happened migrating Learning Management into this model,
including the dead ends, so the next module migration (or anyone auditing this one) has the real
story — not a cleaned-up summary.

### Goal

Move LMS functionality into `services/LearningManagement/LMS.Web` as a real, independently owned
module, following the unified registry model, while keeping the shell's UX intact.

### Steps taken, in order

1. Built out `LMS.Web` (Domain/Application/Infrastructure/API/Web) with its own `Dashboard.razor`
   at `/lms`, using `ICourseRepository`, `IAssignmentRepository`, `ILearnerProgressRepository`,
   etc.
2. Created `BusinessAsUsual.Core/Modules/Registries/LMSModuleRegistry.cs` as LMS's single source
   of truth: Key `lms`, Name `Learning Management`, Route `/lms`, `School` icon, and
   `ModuleFeature`s for My Courses, Course Catalog, My Certificates, Course Management, Learning
   Paths, Assignments, Learner Progress, Grade Quizzes, Analytics, and Reports — each with routes
   under `/lms/...` and `/lms/admin/...`.
3. Added `ModuleFeature.DashboardGroup` to the shared model and assigned LMS features to **"My
   Learning"** (My Courses, Course Catalog, My Certificates) and **"Administration"** (everything
   else), so the dashboard could present learner-facing vs. admin-facing cards under separate
   headers.
4. Refactored `LMS.Web`'s `Dashboard.razor` to be registry-driven (iterating `Definition.Features`,
   grouped by `DashboardGroup`) instead of hand-coded cards.
5. Added `LMSModuleRegistry.Definition` to `ModuleDiscoveryService.MigratedModuleRegistries` and
   removed LMS's old hardcoded fallback `ModuleDto`/navigation block from `ModuleDiscoveryService`,
   so the shell's module list and sidebar nav for LMS come entirely from the registry.
6. Added a project reference from `BusinessAsUsual.Web.csproj` to `LMS.Web.csproj`, and added
   `LMS.Web`'s component assembly to `App.razor`'s `_additionalAssemblies`.

### What broke, and why

- **`/` route collision.** `LMS.Web`'s `Dashboard.razor` originally also declared `@page "/"` (in
  addition to `/lms`), which collided with the shell's own `BusinessAsUsual.Web.Pages.Home` once
  both assemblies were in the same `Router`. **Fix:** removed `@page "/"` from the LMS dashboard;
  `/lms` is its only route.
- **Duplicate legacy routes.** The shell still contained an older, hand-built LMS implementation
  at `frontend/BusinessAsUsual.Web/Modules/LMS/Pages/**` (Index, Courses, CourseViewer,
  MyCertificates, MyCourses, and an `Admin/` subtree) claiming the same routes (`/lms`,
  `/lms/courses`, several `/lms/admin/*`) now also claimed by `LMS.Web`. With both assemblies
  loaded, this produced ambiguous-route errors.
- **First fix attempt (reverted): compile-exclude the old folder.** Tried adding
  `DefaultItemExcludes`/manual `<Compile Remove>`/`<Compile Include>` entries in
  `BusinessAsUsual.Web.csproj` to exclude `Modules/LMS/Pages/**` and `Modules/LMS/Shared/**` from
  compilation while leaving the folder on disk. This broke the build with missing-namespace/
  missing-type errors, because `MainTopBar.razor` actively renders `NotificationBell`, which lives
  in `Modules/LMS/Components/` — a sibling folder to the routed pages that was *not* meant to be
  excluded, and the broad exclude pattern caught collateral files.
- **Decision point.** Rather than keep fighting partial-exclusion rules, the explicit decision was
  made to **delete the old routed LMS implementation outright**, since `LMS.Web` already had
  equivalent or better functionality, and anything found missing later could be recreated. This is
  a deliberate, permanent choice — the legacy routed pages are not "paused" or "hidden", they are
  gone.
- **What was deleted:** `Modules/LMS/Pages/Index.razor`, `Modules/LMS/Pages/Courses.razor`,
  `Modules/LMS/Pages/CourseViewer.razor`, `Modules/LMS/Pages/MyCertificates.razor`,
  `Modules/LMS/Pages/MyCourses.razor`, all of `Modules/LMS/Pages/Admin/**`,
  `Modules/LMS/Shared/DTOs/LearningAnalyticsDto.cs`, `Modules/LMS/Shared/DTOs/LearningPathDto.cs`,
  and `Modules/_Shared/LMSLandingBase.cs` (orphaned base class only inherited by the deleted
  `Index.razor`).
- **What was kept:** `Modules/LMS/Components/**` (NotificationBell, QuizViewer, CertificateCard,
  ContentBlockEditor, FileBlock, ImageBlock, MediaUploader, QuizEditor, VideoBlock) — these are
  shared/presentational components with no `@page` routes, and `NotificationBell` specifically is
  still rendered directly by the shell's `MainTopBar.razor`. **This folder should eventually be
  reviewed and either moved to a neutral shared location or formally re-homed, but it was
  intentionally not touched during this migration** to avoid re-breaking the build.
- **Result:** after deletion, `BusinessAsUsual.Web` built successfully with `LMS.Web` fully wired
  into the shell Router.

### The sidebar bug (found and fixed after the build was green)

Even with a successful build, the LMS sidebar did not appear when navigating to `/lms`. Root
cause, found in `frontend/BusinessAsUsual.Web/Components/Layout/MainLayout.razor.cs`:

- `MainLayout.razor` only renders the `<Sidebar>` when `_currentModule is not null`, and passes it
  `ActiveModule`, computed as `Modules.FirstOrDefault(m => m.Name == _currentModule)`.
- `Modules` is built from `ModuleDiscoveryService.GetModulesWithUiAsync()`, mapping each discovered
  module's `Name = m.DisplayName` — for LMS, that's `"Learning Management"` (from the registry).
- `UpdateModuleFromUri(string uri)` contained a **legacy hardcoded `if/else` chain** mapping URL
  prefixes straight to display-name strings, predating the registry:
  `else if (path.StartsWith("/lms")) _currentModule = "Learning";`
- `"Learning" != "Learning Management"` — so `ActiveModule` always resolved to `null` for `/lms`,
  even though `Modules` did contain a correct LMS entry and the drawer itself still rendered
  (because that visibility check was on the raw, non-null `_currentModule` string, not on
  `ActiveModule`). The result was an empty/blank sidebar specifically for LMS.
- This hardcoded chain had the same latent risk for *every* module it listed (HR, Finance, CRM,
  Inventory, Sales, Services, Platform, Timekeeping, Contract Audit, Admin) — any future rename of
  a registry's `DisplayName` would silently break that module's sidebar the same way.

**Fix:** replaced the entire hardcoded `if/else` chain with a generic match: take the first path
segment and look up a module by `Key` (not display name) in the already-loaded `Modules` list:

```csharp
var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
if (segments.Length > 0 && Modules.Any())
{
    var moduleKey = segments[0];
    var module = Modules.FirstOrDefault(m =>
        string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
    _currentModule = module?.Name;
}
else
{
    _currentModule = null;
}
```

Because `ModuleDefinition.Key` is populated directly from the discovery service
(`Key = m.Key`), this stays in sync with every registry automatically and removes the
display-name drift risk for all modules, not just LMS.

> **Status at time of writing:** this fix has been applied and the project builds successfully.
> Runtime verification (confirming the sidebar actually renders LMS nav items when navigating to
> `/lms`) should be done and this note updated/removed once confirmed.

### Housekeeping: LMS dashboard brought up to the Dashboard Page Standard

After the sidebar fix, the LMS dashboard
(`services/LearningManagement/LMS.Web/Components/Pages/Dashboard.razor`) was reworked to match the
[Dashboard Page Standard](#dashboard-page-standard) above (previously it used a different card
shape — left-aligned content in a `MudStack`, no Quick Actions/Alerts/About/Module Info sections).
Changes:

- Feature cards converted to the centered icon → title → blurb → stat chip → full-width button
  shape, `xs=12 sm=6 md=4 lg=3` grid, grouped by `DashboardGroup` ("My Learning" /
  "Administration") with a `Typo.h5` header per group — same visual language as Inventory, with
  LMS's grouping kept as an additive enhancement.
- Added a **Quick Actions** card (Continue Learning, Browse Course Catalog, Create New Course,
  Manage Assignments).
- Added an **Alerts & Notifications** card (active assignment count, low completion-rate warning,
  or an all-clear success alert).
- Added an **About Learning Management Module** section listing Course Catalog, Learning Paths,
  Assignments & Tracking, Quizzes & Assessments, Certificates, and Learner Progress & Analytics as
  capabilities.
- Added a **Module Info** panel (Module ID `lms`, Version, Mobile Support, Status).
- Added the shared `.mud-card-hover` hover-lift style block.

### Lessons Learned (apply to the next module migration)

1. **Every module's Web assembly must be added to both places**: the shell's `.csproj` project
   reference *and* `App.razor`'s `_additionalAssemblies`. Missing either one means the module's
   pages are simply never reachable (reference missing → compile error; assembly-list missing →
   404/NotFound at runtime).
2. **A module's dashboard page must never declare `@page "/"`.** Only the shell owns `/`.
3. **When a module's new Web project and an old in-shell routed implementation both exist, delete
   the old routed pages before — not after — wiring in the new assembly.** Partial exclusion
   (`DefaultItemExcludes`/`<Compile Remove>`) is fragile when shared, still-used components live in
   the same folder tree as the routed pages being retired.
4. **Before deleting a legacy module folder, grep the shell for usages of anything in it.**
   `NotificationBell` almost got deleted along with the rest of LMS's old folder because it lived
   in a sibling `Components/` directory — it's still a hard dependency of `MainTopBar`.
5. **A successful build proves compilation only — it does not prove the sidebar/dashboard/nav
   actually work at runtime.** Always manually verify (or write a test for) active-module
   resolution after wiring in a new module, especially if the shell has any hardcoded string
   mapping anywhere in its navigation logic (see the `UpdateModuleFromUri` bug above). Prefer
   `Key`-based lookups over `Name`/`DisplayName`-based lookups for anything matched against a URL
   segment, since keys are stable, lowercase, and route-shaped, while display names are free text
   meant for humans.
6. **Audit every "legacy hardcoded" `if/else` or `switch` chain touching module names when
   migrating a module onto the registry.** These chains are exactly where display-name drift bugs
   like the LMS sidebar bug hide, and they are not caught by the compiler.
7. **Bring every migrated module's dashboard into alignment with the Dashboard Page Standard as
   part of the migration**, not as a follow-up — it's easy to defer and then forget, and users
   notice inconsistent dashboards across modules immediately.

---

### Shell embedding model

Each migrated service's `MainLayout.razor` is intentionally minimal — it supplies only MudBlazor
providers (`MudThemeProvider`, `MudPopoverProvider`, `MudDialogProvider`, `MudSnackbarProvider`)
and renders `@Body`, without duplicating the shell's top bar/sidebar/nav chrome, because the
service runs embedded (iframe) inside `BusinessAsUsual.Web`, which owns that chrome globally (see
`MainTopBar.razor`, `Sidebar.razor`). Example comment from
`services/HR/HR.Web/Components/Layout/MainLayout.razor`:
> "HR.Web always runs embedded inside the BusinessAsUsual.Web shell (iframe), which already
> provides the top bar, sidebar, and page chrome."

`services/LearningManagement/LMS.Web/Components/Layout/MainLayout.razor` already follows this same
convention, so it is ready to be embedded the same way once it has a registry entry.

### What this makes obsolete (decommission candidates)

Once every active module has a `*ModuleRegistry` entry and the shell has been updated to read from
it, the following become redundant and can eventually be deleted **module-by-module** (do not
bulk-delete until every active module is covered, since the shell still depends on the legacy path
for anything not yet migrated):

- **`ModuleCatalog.cs`** (`BusinessAsUsual.Core/Modules/ModuleCatalog.cs`) — superseded by the
  `*ModuleRegistry` definitions. Its own header comment admits it must be "kept in sync with
  `ModuleDiscoveryService.GetFallbackModules()`" — i.e. it is itself one half of the duplication
  problem this overhaul solves.
- **`ModuleDiscoveryService.GetFallbackModules()`** (`frontend/BusinessAsUsual.Web/Services/ModuleDiscoveryService.cs`)
  — the shell's hardcoded fallback module list (currently forced into permanent use because the
  real Module Registry HTTP lookup is disabled — see the `TEMPORARY:` comment in
  `RefreshCacheIfNeeded`). Each `*ModuleRegistry.Definition` is meant to replace the corresponding
  hand-written section of this method, but **the bridge from registries → shell module list has not
  been built yet** — confirm this before assuming shell nav reflects registry changes automatically.
- Hand-written dashboard card grids previously embedded directly in each module's
  `Home.razor`/`Index.razor` markup.
- Per-module `*_SUBMODULES.md` docs (breadcrumbs are now generated from the registry via
  `ModuleBreadcrumbBuilder`, so standalone breadcrumb docs are no longer needed per module).

### Pending work

- Create `LMSModuleRegistry.cs` (Key `"lms"`) mirroring `HRModuleRegistry`/`CrmModuleRegistry.cs`,
  with features for Courses/Learning Paths, Assignments, Certificates, Quiz Grading,
  Analytics/Reports, etc., pointing at LMS.Web's actual routes.
- Build the bridge so the shell's `ModuleDiscoveryService` sources its module list from
  `*ModuleRegistry` definitions instead of (or in addition to, during transition) its own
  `GetFallbackModules()`.
- Once LMS.Web has a registry entry and is wired into the shell's module list, retire
  `frontend/BusinessAsUsual.Web/Modules/LMS` from active routing (keep its source as an archival
  reference per current plan) and plan its eventual deletion alongside the other legacy artifacts
  above.

---

## Legacy System (superseded by `ModuleRegistryEntry` above, kept for historical context)

---

## Active Modules (Implemented & In Shell)

These modules are built, deployed, and accessible through the shell:

| Module | Key | Group | Route | Icon | Port(API) | Port(HTTPS) | Status |
|--------|-----|-------|-------|------|-----------|-------------|---------|
| **HR** | `hr` | HR & People | `/hr` | `Icons.Material.Filled.People` | 7200 | 7201 | ✅ Active |
| **Finance** | `finance` | Financial | `/finance` | `Icons.Material.Filled.AttachMoney` | 7100 | 7101 | ✅ Active |
| **CRM** | `crm` | Sales & CRM | `/crm` | `Icons.Material.Filled.ContactPhone` | 7300 | 7301 | ✅ Active |
| **Inventory** | `inventory` | Operations | `/inventory` | `Icons.Material.Filled.Inventory2` | 7250 | 7251 | ✅ Active |
| **Sales** | `sales` | Sales & CRM | `/sales` | `Icons.Material.Filled.ShoppingCart` | 7050 | 7051 | ✅ Active |
| **Services** | `services` | Operations | `/services` | `Icons.Material.Filled.MiscellaneousServices` | 7286 | 7285 | ✅ Active |

---

## Platform Modules (System-Level, To Be Built)

These are cross-cutting system modules defined in ModuleCatalog but not yet implemented:

| Module | Key | Submodules | Priority | Notes |
|--------|-----|------------|----------|-------|
| **User Management** | `usermanagement` | Users, Roles, Permissions | High | Core auth/authz |
| **Audit Logs** | `auditlogs` | System Events, Security Events | High | Compliance |
| **Notifications** | `notifications` | Email, SMS, Push | Medium | Cross-module |
| **Reporting** | `reporting` | Dashboards, Exports, KPIs | Medium | Analytics |
| **Integrations** | `integrations` | API Keys, Webhooks, Connectors | Low | Extensibility |
| **Settings** | `settings` | Company Profile, Preferences | Medium | Config |
| **Localization** | `localization` | Languages, Regions | Low | i18n |

---

## Module Navigation Hierarchy (From GetFallbackModules)

### HR Module
```
Home (/hr)
├── Employee Management
│   ├── All Employees (/hr/employees)
│   └── Add Employee (/hr/employees/new)
├── Departments
│   ├── All Departments (/hr/departments)
│   └── Add Department (/hr/departments/new)
├── Recruiting
│   ├── Applicants (/hr/applicants)
│   └── Interviews (/hr/interviews)
├── Performance
│   ├── Reviews (/hr/reviews)
│   └── Goals (/hr/goals)
├── Training
│   ├── Courses (/hr/courses)
│   └── Certifications (/hr/certifications)
├── Timekeeping
│   ├── Timesheets (/hr/timesheets)
│   └── Approvals (/hr/approvals)
├── HR Administration
│   ├── Onboarding (/hr/onboarding)
│   └── Benefits (/hr/benefits)
└── Reports (/hr/reports)
```

### Finance Module
```
Home (/finance)
├── Accounts Receivable
│   ├── Invoices (/finance/invoices)
│   └── Collections (/finance/receivables/collections)
├── Accounts Payable
│   ├── Bills (/finance/payables/bills)
│   └── Vendor Payments (/finance/payables/vendor-payments)
├── General Ledger
│   ├── Chart of Accounts (/finance/gl/chart-of-accounts)
│   ├── Journal Entries (/finance/gl/journal-entries)
│   └── Trial Balance (/finance/gl/trial-balance)
├── Banking (/finance/banking)
├── Payments (/finance/payments)
├── Payroll (/finance/payroll)
└── Reports (/finance/reports)
```

### CRM Module
```
Home (/crm)
├── Leads
│   ├── All Leads (/crm/leads)
│   └── Add Lead (/crm/leads/new)
├── Opportunities
│   ├── All Opportunities (/crm/opportunities)
│   ├── Pipeline Board (/crm/pipeline)
│   └── Add Opportunity (/crm/opportunities/new)
├── Customers
│   ├── All Customers (/crm/customers)
│   └── Add Customer (/crm/customers/new)
├── Activities (/crm/activities)
├── Email Templates (/crm/email-templates)
├── Reports (/crm/reports)
└── Settings (/crm/settings)
```

### Inventory Module
```
Home (/inventory)
├── Products
│   ├── All Products (/inventory/products)
│   └── Add Product (/inventory/products/new)
├── Warehouses
│   ├── All Warehouses (/inventory/warehouses)
│   └── Add Warehouse (/inventory/warehouses/new)
├── Stock Management (/inventory/stock)
├── Purchase Orders (/inventory/purchase-orders)
├── Suppliers (/inventory/suppliers)
└── Reports (/inventory/reports)
```

### Sales Module
```
Home (/sales)
├── Quotes
│   ├── All Quotes (/sales/quotes)
│   └── Create Quote (/sales/quotes/new)
├── Orders
│   ├── All Orders (/sales/orders)
│   └── Create Order (/sales/orders/new)
├── Customers
│   ├── All Customers (/sales/customers)
│   └── Add Customer (/sales/customers/new)
└── Reports (/sales/reports)
```

### Services Module
```
Home (/services)
├── Service Catalog (/services/list)
├── Providers (/services/providers) [Coming Soon]
├── Appointments (/services/appointments) [Coming Soon]
└── Reports (/services/reports) [Coming Soon]
```

---

## Planned Modules (ModuleCatalog Only)

Modules defined in ModuleCatalog but not yet in GetFallbackModules:

### Financial (Extended)
- Billing, Banking, Budgeting, Taxation

### Sales & CRM (Extended)
- Customers, Quotes, Orders, Subscriptions, POS, Products, Menu, Customer Portal

### Operations (Extended)
- Warehousing, Purchasing, Procurement, Suppliers, Equipment, Maintenance, Vehicles
- Fleet Management, Logistics, Routing, Scheduling, Projects, Tasks, Jobs, Workflows
- Replenishment, Forecasting, Quality Control, Compliance, Asset Management

### Documents & Communication
- Documents, Messaging, Knowledge Base, File Storage

### Industry-Specific
- Healthcare (Patients, Clinical Notes)
- Hospitality (Reservations, Events)
- Mining (Safety)
- Professional Services (Contracts, Field Service)

---

## Maintenance Protocol (Legacy)

> **Note:** This protocol applies to modules still on the old `ModuleCatalog.cs` /
> `GetFallbackModules()` path only. For any module with a `*ModuleRegistry.cs` entry under
> `BusinessAsUsual.Core/Modules/Registries/`, update that single `Definition` instead \u2014 see
> ["Current Architecture: ModuleRegistryEntry"](#current-architecture-moduleregistryentry) above.

**CRITICAL**: When adding or modifying a module still on the legacy path, update BOTH:

1. ✅ **ModuleCatalog.cs** (`BusinessAsUsual.Core/Modules/ModuleCatalog.cs`)
   - Add/update module definition with Group, Key, Name, Submodules

2. ✅ **GetFallbackModules()** (`frontend/BusinessAsUsual.Web/Services/ModuleDiscoveryService.cs`)
   - Add/update ModuleDto with full navigation hierarchy, icons, routes

**Format for ModuleCatalog.cs:**
```csharp
new("GroupName", "ModuleKey", "Display Name", new []
{
	new SubmoduleDefinition("SubKey", "Sub Display Name"),
	// ...
})
```

**Format for GetFallbackModules():**
```csharp
new ModuleDto
{
	ModuleId = "modulekey",
	Key = "modulekey",
	DisplayName = "Display Name",
	Description = "Short description",
	UiEntryPoint = "/modulekey",
	Icon = Icons.Material.Filled.IconName,
	IsActive = true,
	NavigationItems = new List<NavigationItemDto>
	{
		new() { Label = "Home", Route = "/modulekey", Icon = Icons.Material.Filled.Home },
		// ... groups with Children
	}
}
```

---

## Icon Color Guidelines Reference

When adding module dashboard submodule cards:

| Color | MudBlazor Value | Use Cases |
|-------|----------------|-----------|
| **Primary** (Blue) | `Color.Primary` | Core features, main workflows |
| **Success** (Green) | `Color.Success` | Positive actions, relationships |
| **Info** (Cyan) | `Color.Info` | Infrastructure, locations |
| **Warning** (Amber) | `Color.Warning` | Monitoring, alerts |
| **Tertiary** (Purple) | `Color.Tertiary` | Secondary workflows |
| **Secondary** (Dark) | `Color.Secondary` | Analytics, reporting |
| **Default** (Gray) | `Color.Default` | Coming soon features |

---

## Port Allocation

See `docs/PORT_REGISTRY.md` for authoritative port assignments.

**Current Ranges:**
- Platform Services: 5000-5099
- Business Modules HTTP: 7000-7399
- Business Modules HTTPS: 7000-7399
- **Platform Module (Reserved)**: 7400-7499

---

*Last Updated: [Auto-generated during plan execution]*
