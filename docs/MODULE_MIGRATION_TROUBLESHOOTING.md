# Module Migration — Troubleshooting & Lessons Learned

This is a living log of real problems hit while migrating business modules into the unified
`ModuleRegistryEntry` model and the assembly-based shell router, plus the checklist that came out
of each one. It is deliberately written as a troubleshooting guide, not a polished retrospective —
future module migrations should read this *before* starting, and add to it when something new
breaks.

See `docs/MODULE_CATALOG_UNIFIED_REFERENCE.md` for the architecture itself (`ModuleRegistryEntry`,
the Dashboard Page Standard, and the detailed LMS migration narrative). This document focuses on
**symptoms → root causes → fixes → checklist items**, generalized across modules.

---

## Pre-flight checklist for any new module migration

Do these in order, *before* declaring a module "migrated":

1. [ ] Create `BusinessAsUsual.Core/Modules/Registries/{Module}ModuleRegistry.cs` with a complete
   `ModuleRegistryEntry` (`Key`, `Name`, `Route`, `Icon`, `Features`, `Actions`).
2. [ ] Add the module's `Definition` to `ModuleDiscoveryService.MigratedModuleRegistries` and
   remove any hardcoded fallback entry for it in `ModuleCatalog.GetFallbackModules()`.
3. [ ] Add a project reference from `BusinessAsUsual.Web.csproj` to the module's `*.Web.csproj`.
4. [ ] Add the module's Web component assembly to `App.razor`'s `_additionalAssemblies`.
5. [ ] Confirm the module's dashboard page declares **only** `@page "/{moduleKey}"` — never
   `@page "/"`.
6. [ ] If an old, hand-built routed implementation of this module already exists inside the shell
   (e.g. `frontend/BusinessAsUsual.Web/Modules/{Module}/Pages/**`), **delete it** rather than
   excluding it from compilation (see "Symptom: missing-type/namespace errors" below).
7. [ ] Before deleting anything, grep the shell for usages of components in that folder — some
   may be shared, non-routed components still depended on elsewhere (see "Symptom: deleting a
   legacy folder breaks the build" below).
8. [ ] Build the shell. A successful build only proves compilation — continue to step 9.
9. [ ] Manually navigate to `/{moduleKey}` and confirm: the sidebar renders the module's nav items,
   the dashboard renders feature cards, and breadcrumbs resolve correctly. See "Symptom: sidebar
   is empty/missing despite a successful build" below — this is the single most common silent
   failure in this migration process.
10. [ ] Bring the module's dashboard page into alignment with the Dashboard Page Standard (see the
	unified reference doc) as part of this migration, not a follow-up task.

---

## Symptom: duplicate/ambiguous route exception after adding a module's assembly to the shell

**Example error shape:** an `AmbiguousMatchException`-style error at startup or navigation,
naming two components that both claim the same route (e.g. two different types both mapped to
`/lms` or `/lms/courses`).

**Root cause:** the shell's `App.razor` `Router` loads routable components from *every* assembly
listed in `_additionalAssemblies` plus `AppAssembly` itself. If an old, hand-built routed
implementation of the module still lives inside the shell (e.g.
`frontend/BusinessAsUsual.Web/Modules/{Module}/Pages/**`) with its own `@page` directives, and the
module's new dedicated `*.Web` project is also now in that list, both components claim the same
route simultaneously.

**Fix:** delete the old routed pages. Do not try to keep both and "pick one" via ordering — Blazor
does not support that, and the error is fatal.

**Related:** if the *new* module's dashboard also declares `@page "/"` (in addition to its real
route like `/lms`), it will collide with the shell's own `Home` page the same way. A module's root
dashboard must only own `/{moduleKey}`.

---

## Symptom: missing-type/namespace errors after excluding a legacy folder from compilation

**What was tried:** adding `DefaultItemExcludes` or manual `<Compile Remove>`/`<Compile Include>`
entries in the shell's `.csproj` to exclude an old module folder (e.g. `Modules/LMS/Pages/**`,
`Modules/LMS/Shared/**`) from compilation, while leaving the files on disk — the idea being to
"soft-retire" the old code without deleting it yet.

**What broke:** the build failed with missing-namespace/missing-type errors, because other,
*still-used* shell components (e.g. `MainTopBar.razor` rendering `NotificationBell`) referenced
types that lived in a **sibling folder** under the same module tree (e.g.
`Modules/LMS/Components/`) that got caught by an overly broad exclude glob.

**Fix:** don't try to partially exclude a legacy module folder with glob patterns. Instead:
1. Identify every file under the legacy folder that is still referenced elsewhere in the shell
   (grep for its type/component name across the shell project).
2. Physically delete only the routed pages (`@page`-bearing `.razor` files) and any DTOs/base
   classes exclusively used by them.
3. Leave shared/presentational components that are still referenced in place — and mark the
   whole arrangement as a known cleanup item (see "What was kept" in the LMS account in the
   unified reference doc) rather than silently leaving it ambiguous.

---

## Symptom: deleting a legacy module folder breaks the build

**Root cause:** a legacy module folder slated for deletion can contain more than just the routed
pages being retired — it can also contain shared components the shell actively depends on outside
of routing (e.g. a notification bell rendered from the top bar, a reusable editor component, a
card component used elsewhere).

**Fix:** before deleting, search the whole shell project for references to every file in the
folder, not just the `@page`-bearing ones. Delete only what has zero remaining references. Treat
anything with remaining references as a separate, explicit "move to a neutral shared location"
task — don't block the migration on it, but don't delete it either.

---

## Symptom: sidebar is empty/missing despite a successful build

**This is the most dangerous failure mode in this process, because the build gives you false
confidence.** A clean, successful build says nothing about whether:
- the shell's module-discovery list actually contains the migrated module,
- the active-module resolution logic can match the current URL to that module, or
- the sidebar actually receives a non-null module and renders its nav items.

**Known root cause (found in the LMS migration):**
`frontend/BusinessAsUsual.Web/Components/Layout/MainLayout.razor.cs` historically resolved the
"current module" for sidebar purposes via a **hardcoded `if/else` chain** matching URL prefixes to
hand-typed display-name strings, e.g.:

```csharp
else if (path.StartsWith("/lms"))
	_currentModule = "Learning";
```

Meanwhile, the sidebar's data source (`ActiveModule`) looked up a module by matching that string
against `ModuleDefinition.Name`, which is populated from the registry's `DisplayName`/`Name` (for
LMS: `"Learning Management"`). Because `"Learning" != "Learning Management"`, the lookup always
returned `null`, so `Sidebar`'s `CurrentModule` parameter was `null` and nothing rendered — even
though the surrounding `<MudDrawer>` still appeared, because its visibility check used the raw,
non-null `_currentModule` string rather than the resolved module object.

**This is a class of bug, not a one-off.** Any hardcoded string anywhere in shell navigation logic
that must match a registry's `Name`/`DisplayName` is a latent trap: a future rename of a registry's
`Name` (for *any* module, not just the one that broke) silently reintroduces this exact failure,
with no compiler error and only a visual symptom (empty sidebar) to notice it by.

**Fix (generalized, applied in the LMS case):** never hand-map URL prefixes to a copy of a
module's display name. Instead, parse the first URL path segment and match it against the already
discovered module list by **`Key`** (stable, lowercase, route-shaped — e.g. `"lms"`), not by
`Name`/`DisplayName` (free text meant for humans, and not guaranteed stable):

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

**Verification step this bug teaches us to never skip again:** after wiring in a new module (or
touching shell navigation code at all), actually navigate to the module's route in a running
instance and confirm the sidebar renders nav items — don't rely on "it builds" as proof.

---

## General principles extracted from the above

1. **Registries are the only place module identity should be typed by hand.** Anywhere else in the
   shell that needs to match a module (sidebar resolution, breadcrumbs, dashboards) should look
   values up from the registry/discovery service, never re-type a module's name or route as a
   literal string.
2. **`Key` is for machines, `Name`/`DisplayName` is for humans.** Match on `Key` whenever the
   comparison is against something URL- or code-shaped. Reserve `Name` comparisons for places that
   are genuinely rendering to a human (labels, headers).
3. **Deletion is faster and safer than partial exclusion** when retiring legacy routed code that
   collides with a new module assembly, as long as you first verify nothing else still depends on
   files in the same folder.
4. **A green build is necessary, not sufficient.** Always do a runtime pass (manual navigation, or
   better, an automated test) over: module discovery list, sidebar nav rendering, dashboard
   rendering, and breadcrumb rendering for the newly migrated module.
5. **Every module migration should leave the module's dashboard conforming to the Dashboard Page
   Standard** (see `docs/MODULE_CATALOG_UNIFIED_REFERENCE.md`) — don't defer visual consistency to
   "later," it doesn't reliably happen later.

---

## Log of migrations that hit issues documented here

| Module | Issues hit | Where documented |
|---|---|---|
| Learning Management (LMS) | `/` route collision, duplicate legacy routes, broken partial-exclusion attempt, sidebar display-name mismatch bug | `docs/MODULE_CATALOG_UNIFIED_REFERENCE.md` → "LMS Migration — True Account" |

Add a row here for every future module migration that hits something new, even if it's "none of
the above" — that absence of new issues is itself useful signal.
