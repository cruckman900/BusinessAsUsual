# Business As Usual — Localization & Internationalization Plan

> Status: **Stage A complete and verified. Stage B complete — shared shell components (MainLayout, MainTopBar, AppBottomBar, Sidebar, UserMenu, ThemeChooser, TenantDisplay, CompanyPicker, AiAssistant, LanguageSelector) and all shell pages (Home, Signup, Dashboard, Settings, Profile, CustomThemes, ContrastAudit, Notifications, Help, About, AppDownload, NotFound) are localized using `SharedResources.en-US.resx`. Notification controls (NotificationCard, NotificationBell), TimeClock, and ThemeChooser theme display names are also localized. Next: Stage C (module extraction) and/or Stage D (backend/API localization).**
> Owner: TBD
> Last updated: see git history for this file

> **Workflow note (large-file tool limitation):** The AI assistant's file-read
> tool truncates large files at a fixed line count (observed around
> 130-180 lines) and repeated re-reads of the same file return the same
> truncated prefix rather than paging forward — this is a hard tool
> constraint, not something fixable by retrying. `get_symbols` can page
> around this but only works while a debugger is attached and paused at a
> breakpoint. Large module `.razor` files (HR.Web, CRM.Web, Finance.Web
> pages, etc. commonly exceed 150-300 lines) will hit this wall.
>
> **Workaround that actually works:** for any file this affects, the user
> pastes the full file content directly into the chat instead of asking the
> assistant to `read_file` it. The assistant then performs the
> localization/edit based on the pasted content and applies the change with
> `replace_string_in_file`/`multi_replace_string_in_file` as normal. When
> starting work on a new module file, name the module + file path first, and
> if the assistant's own `read_file` attempt comes back truncated, ask the
> user to paste the file instead of retrying `read_file` repeatedly.
>
> **Do English and French together:** Since Stage E (translation) is
> otherwise a separate, very large pass, the current working agreement is
> to add the French (`SharedResources.fr.resx` or module-equivalent
> `.fr.resx`) entry at the same time as the English entry for every new key,
> for every module worked on in Stage C. This keeps French at parity with
> English incrementally instead of as a giant catch-up pass later, at the
> cost of slightly more work per key. The other 8 languages (en-GB, es, de,
> it, pt-BR, ja, zh-CN, ko) remain deferred to a dedicated Stage E pass.

This document is the authoritative, stage-by-stage plan for adding full
localization (UI strings + backend/API messages) across the BusinessAsUsual
solution, for all 10 languages currently listed in `LanguageSelector.razor`:

`en-US, en-GB, es, fr, de, it, pt-BR, ja, zh-CN, ko`

It is written so that each stage can be picked up independently, by any
contributor (human or AI assistant), without needing the full prior
conversation history. Each stage lists: goal, scope, concrete tasks,
acceptance criteria, and risks/gotchas.

---

## 0. Architecture context (read this first)

- **Correction (discovered during Stage C, CRM.Web):** each module project
  (`HR.Web`, `CRM.Web`, `Finance.Web`, `Inventory.Web`, `Sales.Web`,
  `Services.Web`, `Platform.Web`) is actually its **own independent
  ASP.NET Core / Blazor Server host process**, with its own `Program.cs` and
  its own port (e.g. CRM.Web = API 5004 / Web UI 5003), not merely an
  `AdditionalAssemblies` passenger inside a single `BusinessAsUsual.Web`
  circuit. This means **every module host needs its own copy of the
  localization plumbing**: `builder.Services.AddLocalization()`,
  `Configure<RequestLocalizationOptions>()` with the same 10-culture list,
  `app.UseRequestLocalization()`, and its own `/culture/set` GET+POST
  endpoint pair (mirroring `BusinessAsUsual.Web.Program.MapCultureEndpoints`).
  Each module also needs its own `Resources/SharedResources.cs` marker
  class + `SharedResources.en-US.resx` / `SharedResources.fr.resx` (per the
  user's Stage C decision to keep per-module resource catalogs rather than
  reusing the host's `SharedResources`).
- **Cookie-sharing realization:** the culture cookie
  (`CookieRequestCultureProvider.DefaultCookieName`, i.e.
  `.AspNetCore.Culture`) is written by `SetCultureAndRedirect` with **no
  explicit `Domain`** set on `CookieOptions`. Per RFC 6265, cookie
  domain-matching ignores port entirely, so a host-only cookie set by
  `BusinessAsUsual.Web` at `localhost:5000` is automatically sent by the
  browser to every other module host running under the same hostname
  (`localhost:5003` for CRM.Web, etc.), regardless of port. This means **no
  special cross-module cookie plumbing is required** — as long as each
  module's own `RequestLocalizationOptions` includes
  `CookieRequestCultureProvider` (which it must, per above), it will
  automatically honor whatever culture was last selected via the host's
  `LanguageSelector`, with zero extra wiring. The per-module `/culture/set`
  endpoint is still worth adding so a module can independently set/accept
  culture if a user lands there directly without going through the host
  shell first (e.g. a bookmarked module URL). This only holds true for
  same-hostname deployments (e.g. all modules behind `localhost` or a
  shared domain in prod); if modules are ever deployed under genuinely
  different hostnames, the cookie will not be shared and a different
  mechanism (e.g. a shared-domain cookie, SSO-style culture propagation, or
  query-string forwarding) would be needed instead.
- Backend APIs (`HR.API`, `CRM.API`, `Finance.API`, `Sales.API`,
  `Inventory.API`, `Services.API`, `Platform.API`, `ModuleRegistry.API`,
  `LMS.API`, `AI.Api`, plus `backend/BusinessAsUsual.API`) are separate
  ASP.NET Core Web API processes. Each needs its own localization
  middleware + resource files, independent of the Blazor host. These should
  be treated as a distinct phase (Phase D) since they have a different
  request lifecycle (no persistent circuit — `Accept-Language` header or an
  explicit culture claim/header forwarded by `TenantPropagationHandler` is
  the right signal).
- Blazor **Server** (not WASM) cannot hot-swap `CultureInfo` mid-circuit
  reliably for all component trees — the supported pattern is: store the
  culture in a cookie, read it in middleware at the start of each HTTP
  request (which is when a new circuit/prerender happens), and force a full
  page reload (`NavigationManager.NavigateTo(uri, forceLoad: true)`) when
  the user changes language so a fresh circuit is created with the new
  culture already applied.

---

## Stage overview

| Stage | Name | Depends on | Size |
|---|---|---|---|
| A | Infrastructure + culture switching (host only, no translations yet) | — | Small–Medium |
| B | String extraction — main shell (`BusinessAsUsual.Web`) | A | Medium |
| C | String extraction — modules (HR, CRM, Sales, Finance, LMS, Inventory, Services, Platform) | A | Large (biggest phase) |
| D | Backend/API localization (validation + error messages) | — (can run parallel to B/C) | Large |
| E | Translation content for all 10 languages | B, C, D (keys must exist first) | Very large, mostly non-coding |
| F | QA / layout / edge cases | B, C, D, E | Medium |

Recommended order: **A → B → (C and D in parallel, module by module) → E
incrementally per module as C/D land → F continuously**.

**Resource key naming convention (decided):** Stages B and C use short
symbolic resx keys, not raw English sentences — e.g.
`Localizer["Login_SignInButton"]` rather than `Localizer["Sign In"]`.
Convention: `{Component}_{Element}[_Qualifier]`, PascalCase, underscores
between segments (e.g. `Home_HeroTitle`, `CustomThemes_SaveButton`,
`AppBottomBar_CopyrightText`). This is more refactor-safe than
sentence-as-key (an English wording tweak doesn't require renaming the
resx key or re-keying every translation), at the cost of more upfront
naming discipline. Apply consistently across all modules in Stage C too.

---

## Stage A — Infrastructure + culture switching

> **Implementation status: COMPLETE AND VERIFIED.** Implemented in this
> session and confirmed working in-browser (cookie `.AspNetCore.Culture` is
> set correctly on language change and honored on subsequent requests):
> - `Program.cs`: added `SupportedCultures` array, `AddLocalization()`,
>   `Configure<RequestLocalizationOptions>()` (cookie provider first,
>   Accept-Language second, default `en-US`), `app.UseRequestLocalization()`
>   inserted after `UseStaticFiles()`/before `UseRouting()`, and a new
>   `MapCultureEndpoints(app)` call (alongside `MapAccountEndpoints`) which
>   maps both `GET` and `POST /culture/set?culture=xx&returnUrl=...` via a
>   shared `SetCultureAndRedirect` helper that validates the culture against
>   `SupportedCultures`, writes the standard
>   `CookieRequestCultureProvider` cookie (1-year expiry), and redirects to
>   `returnUrl` (default `/`).
> - `Components/LanguageSelector.razor`: removed the old `localStorage`-only
>   persistence; `OnLanguageChanged` now navigates to
>   `/culture/set?culture=...&returnUrl=...` via
>   `NavigationManager.NavigateTo(url, forceLoad: true)`. `OnInitialized`
>   now seeds the selected dropdown value from
>   `CultureInfo.CurrentUICulture.Name` (the culture already resolved by
>   `UseRequestLocalization` for this request) instead of `localStorage`.
> - `Pages/_Host.cshtml`: `<html lang="en">` replaced with
>   `<html lang="@(HttpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture.Name ?? "en-US")">`.
>
> No further work needed for Stage A. Proceed to Stage B (or D) next.

**Goal:** Make `LanguageSelector` actually change the application's culture,
end-to-end, with the existing hardcoded English strings unaffected. No
string extraction yet. This proves the pipeline works before the big
mechanical effort of Stages B/C.

**Scope:** `BusinessAsUsual.Web` only.

**Tasks:**
1. Add `builder.Services.AddLocalization(options => options.ResourcesPath =
   "Resources");` in `Program.cs`.
2. Define supported cultures list (the 10 languages) and configure
   `RequestLocalizationOptions`:
   - `SetDefaultCulture("en-US")`
   - `AddSupportedCultures(...)` / `AddSupportedUICultures(...)` for all 10.
   - Add `CookieRequestCultureProvider` as the (first) provider.
3. Call `app.UseRequestLocalization(...)` early in the middleware pipeline
   (before `UseRouting`/endpoints, after `UseStaticFiles` is fine).
4. Add a minimal API endpoint (similar pattern to the existing
   `/account/login` POST endpoint) e.g. `POST /culture/set` that:
   - Accepts a culture code.
   - Validates it against the supported list (reject unknown codes).
   - Writes the `CookieRequestCultureProvider.MakeCookieValue(...)` cookie.
   - Redirects back to the referring URL (`returnUrl` pattern) with 302.
5. Update `LanguageSelector.razor`:
   - Remove the `localStorage`-only persistence (or keep it only as a UX
	 nicety for pre-selecting the dropdown before the redirect completes).
   - On language change, navigate the browser to `/culture/set?culture=xx&returnUrl=...`
	 via `NavigationManager.NavigateTo(url, forceLoad: true)` (a real HTTP
	 round-trip is required — this cannot be done via JS interop alone
	 because the cookie must be read by server middleware on the next
	 request).
6. Update `<html lang="en">` in `_Host.cshtml` to reflect
   `CultureInfo.CurrentUICulture.Name` (inject via a small Razor Page model
   or `@System.Globalization.CultureInfo.CurrentUICulture.Name` — `_Host.cshtml`
   is a Razor Page, so `HttpContext.Features.Get<IRequestCultureFeature>()`
   is available there).
7. Smoke-test: switching language should persist across a full browser
   refresh (cookie), and `CultureInfo.CurrentCulture` /
   `CultureInfo.CurrentUICulture` should reflect the selection inside a
   Razor component (e.g., temporarily log it or display it in a dev-only
   badge).

**Acceptance criteria:**
- Changing the language in the footer selector triggers a full page
  reload and the `.AspNetCore.Culture` cookie is set correctly.
- Reloading the browser (new tab, same cookie) keeps the previously
  selected culture.
- `CultureInfo.CurrentUICulture` inside any Razor component matches the
  selected language.
- No visible strings have changed yet (expected — no `.resx` files exist
  yet). This stage is purely plumbing.
- Existing login flow, theme system, and AI assistant are unaffected.

**Risks / gotchas:**
- `UseRequestLocalization` must run before anything that depends on
  culture (static file culture-specific routing is NOT used here, keep it
  simple).
- Because `BusinessAsUsual.Web` uses `AdditionalAssemblies` for module
  Razor component trees, and Blazor Server routes everything through the
  same circuit, culture set at circuit-start applies uniformly to all
  module pages too — no extra work needed per module for this stage.
- Forced full-page reload on language change is a UX trade-off
  (momentary flash) but is the standard, supported Blazor Server pattern.
  Do not attempt client-only culture switching.
- Keep the cookie name/value format compatible with
  `CookieRequestCultureProvider.DefaultCookieName` so future ASP.NET Core
  tooling / backend APIs (Stage D) can read the same cookie if desired.

---

**Goal:** Replace hardcoded strings in the main shell with
`IStringLocalizer`-driven lookups, backed by an `en-US` resource file (so
behavior is unchanged until other cultures are translated in Stage E).

**Scope (files, non-exhaustive, expand as found):**
- `Components/Layout/MainLayout.razor`, `Sections/MainTopBar.razor`,
  `Sections/AppBottomBar.razor`, `Sections/Sidebar.razor`
- `Components/UserMenu.razor`, `ThemeChooser.razor`, `LanguageSelector.razor`,
  `TenantDisplay.razor`, `CompanyPicker.razor`, `AiAssistant.razor`
- `Pages/Home.razor`, `Signup.razor`, `Dashboard.razor`, `Settings.razor`,
  `Profile.razor`, `CustomThemes.razor`, `ContrastAudit.razor`,
  `Notifications.razor`, `Help.razor`, `About.razor`, `AppDownload.razor`,
  `NotFound.razor`
- `Components/Layout/LoginLayout.razor`, `SplashLayout.razor`

**Tasks:**
1. Create `Resources/SharedResources.cs` (empty marker class) +
   `Resources/SharedResources.en-US.resx` as the base/neutral resource file
   for shell-wide strings (nav labels, buttons, footer text, common
   validation messages).
2. For page-specific strings, prefer **co-located** resource files (ASP.NET
   Core convention): `Pages/Home.razor` → `Pages/Home.en-US.resx`, accessed
   via `IStringLocalizer<Home>`. This keeps diffs small and ownership clear
   per page.
3. Inject `IStringLocalizer<T>` (or `IStringLocalizer<SharedResources>` for
   cross-cutting strings) into each component via `@inject`.
4. Replace literal strings with `@Localizer["Key"]`, using the **English
   sentence itself as the resx key** (standard ASP.NET Core convention) so
   missing-translation fallback is readable, e.g.
   `@Localizer["Sign In"]` with resx entry `Sign In = Sign In`.
5. Watch for strings inside C# code (`@code` blocks) — e.g. snackbar
   messages, validation errors in `CustomThemes.razor`'s save/preview
   handlers — these also need `Localizer["..."]` calls, not just markup.
6. Leave `MudBlazor` built-in component text (e.g., default ARIA labels)
   alone for this stage — only app-authored strings are in scope.

**Acceptance criteria:**
- All author-written user-facing strings in the listed files are sourced
  from `.resx` files.
- App behaves identically in `en-US` (no visible regressions) since only
  the English resource values exist so far.
- `dotnet build` produces no missing-resource warnings for `en-US`.

**Risks / gotchas:**
- Don't over-extract: internal log messages (`Logger.LogWarning(...)`),
  `Debug.WriteLine`, and developer-facing exception text should **not** be
  localized — only strings rendered to end users in the browser.
- MudBlazor `Label`, `Placeholder`, `Title`, tooltip attributes also count
  as user-facing and need extraction.

---

## Stage C — String extraction: modules

**Goal:** Same mechanical process as Stage B, applied to each module `.Web`
project. This is the largest stage by file count. Treat each module as an
independently shippable unit of work — do not block one module's
localization on another's.

**Suggested order (smallest/highest-value first):**
1. `Platform.Web` (smallest, used across the shell for toasts/smart
   defaults)
2. `HR.Web`
3. `CRM.Web`
4. `Sales.Web`
5. `Finance.Web`
6. `Inventory.Web`
7. `Services.Web`
8. `LMS.Web` (largest — course builder, quiz editor, analytics dashboards
   have significant text content)

**Tasks per module (repeat for each):**
1. Inventory all `.razor` files in `Components/`, `Pages/`, `Modules/*/Pages`
   (per `get_files_in_project` output for that project).
2. Create co-located `.resx` files following the Stage B convention.
3. Extract strings, including:
   - Page titles/headers, button labels, form labels/placeholders
   - Table column headers, empty-state messages, tooltips
   - Client-side validation messages (`DataAnnotations` / FluentValidation
	 attached to Blazor forms — may need
	 `IValidatableObject`/custom validator since `[Required(ErrorMessage=...)]`
	 string literals can't easily pull from `IStringLocalizer`; consider a
	 small helper/resource-backed validation message provider)
4. Confirm module page still renders correctly inside the host (since
   modules run as `AdditionalAssemblies`, not standalone — test navigation
   from the main shell, not just the module's own `.Web` project in
   isolation if it has one).

**Acceptance criteria (per module):**
- No hardcoded user-facing strings remain in that module's Razor files
  (spot-check with a text search for common English words/quotes once
  extraction is "complete").
- Module renders identically in `en-US`.

**Risks / gotchas:**
- Some modules (LMS course content, CRM notes, HR employee records) contain
  **user-entered data**, not app strings — do NOT attempt to localize
  stored data, only the UI chrome around it.
- Large modules should be split into multiple PRs/commits (e.g., by
  `Pages/Admin/*` vs. learner-facing pages) to keep changes reviewable.

---

## Stage D — Backend/API localization

**Goal:** Localize validation and error messages returned by backend APIs,
since the user asked for full-stack localization (not just UI chrome).

**Scope:** `HR.API`, `CRM.API`, `Sales.API`, `Finance.API`, `Inventory.API`,
`Services.API`, `Platform.API`, `ModuleRegistry.API`, `LMS.API`, `AI.Api`,
`backend/BusinessAsUsual.API`.

**Tasks:**
1. Each API needs `AddLocalization()` + `UseRequestLocalization()` in its
   own `Program.cs`, independent of the Blazor host (these are separate
   processes).
2. Decide the culture signal for API requests. Since the Blazor host
   already has a culture cookie (Stage A), the cleanest approach: extend
   `TenantPropagationHandler` (already attaches `X-Company-Id`/`X-Tenant-Db`/
   `X-User-Id` headers to outgoing `HttpClient` calls) to also attach an
   `Accept-Language` header derived from `CultureInfo.CurrentUICulture` on
   the calling circuit. APIs then use standard
   `AcceptLanguageHeaderRequestCultureProvider` (built into
   `RequestLocalizationOptions` by default) — no custom header needed if
   `Accept-Language` is set correctly by the `HttpClient`.
3. Extract validation/error strings:
   - FluentValidation: use `.WithMessage(x => localizer["Key"])` or a
	 shared `IStringLocalizer`-backed `IValidationMessageStore`.
   - DataAnnotations: `[Required(ErrorMessageResourceType = typeof(...),
	 ErrorMessageResourceName = "...")]` or move to FluentValidation if not
	 already used, for easier localization.
   - Ad-hoc `BadRequest("some message")` / exception messages returned in
	 API responses: wrap in `IStringLocalizer`.
4. Keep internal/log-only exception messages in English (not localized) —
   only responses that reach the end user through the Blazor UI matter.

**Acceptance criteria:**
- A validation failure (e.g., missing required field) returns a message in
  the user's selected culture when `Accept-Language` is set.
- Internal server logs remain in English regardless of culture (for
  supportability).

**Risks / gotchas:**
- Each API is a separate deployable; this work must be duplicated with
  consistent conventions across ~10 projects — write a small shared
  helper/extension method (in a shared project, e.g.
  `BusinessAsUsual.Core` or a new `BusinessAsUsual.Shared.Localization`) to
  avoid copy-paste drift.
- Watch for APIs called directly (outside the Blazor host, e.g. mobile
  app/Postman) — `Accept-Language` from an external caller should also be
  respected, so don't *only* rely on the forwarded header from
  `TenantPropagationHandler`; standard ASP.NET Core culture providers
  already check `Accept-Language` from any caller by default, so this
  mostly "just works" once configured.

---

## Stage E — Translation content

**Goal:** Produce actual translated `.resx` files for the remaining 9
cultures, once English keys are stable from Stages B/C/D.

**Tasks:**
1. Once a module/page's English `.resx` is extracted and stable, generate
   sibling files: `Home.es.resx`, `Home.fr.resx`, `Home.de.resx`,
   `Home.it.resx`, `Home.pt-BR.resx`, `Home.ja.resx`, `Home.zh-CN.resx`,
   `Home.ko.resx`, and `Home.en-GB.resx` (mostly identical to `en-US` with
   minor spelling differences, e.g. "customise" vs "customize").
2. Establish a translation workflow: either
   - (a) machine-translate as a first pass (e.g., via a translation API)
	 then flag for human review, or
   - (b) send extracted key lists to a professional translation vendor.
   This decision is a product/budget call, not a coding task — flag it
   back to the user when this stage starts.
3. Track translation completeness per language (simple spreadsheet or a
   small script that diffs keys between `en-US.resx` and each other
   `.resx` to find missing entries) to avoid silently falling back to
   English for untranslated strings.

**Acceptance criteria:**
- Switching to any of the 10 languages shows translated text for all
  strings extracted in Stages B/C/D (with English fallback only for
  genuinely untranslated edge cases, not systematically).

**Risks / gotchas:**
- Translation quality/consistency (tone, terminology) benefits from a
  shared glossary (e.g., "Dashboard", "Tenant", "Company" should translate
  consistently across all modules) — keep one glossary doc per language.

---

## Stage F — QA / layout / edge cases

**Goal:** Catch issues that only appear once multiple languages are live.

**Tasks:**
1. Visual QA for longer strings (German/French run 20-35% longer than
   English) — check buttons, nav labels, and footer controls (notably the
   `ThemeChooser`/`LanguageSelector` footer row fixed widths from the
   recent footer CSS work) don't overflow/wrap awkwardly.
2. Date/number/currency formatting review — confirm MudBlazor components
   and any custom formatting code (e.g., `GetValue`/color formatting in
   `CustomThemes.razor` is unrelated/safe, but financial figures in
   Finance/Sales modules need `CultureInfo`-aware formatting).
3. Re-confirm none of the 10 languages require RTL (they don't — no
   Arabic/Hebrew in the current list) so no RTL CSS work is required at
   this time; revisit if RTL languages are added later.
4. Regression-test login, theme switching, AI assistant, and custom theme
   editor still work correctly under non-English cultures (decimal
   separators in color values, etc., could be a subtle bug source if any
   `.ToString()` call is culture-sensitive where it shouldn't be — e.g.
   hex color strings must remain culture-invariant).

**Acceptance criteria:**
- No layout breakage in any of the 10 languages across the main shell and
  all modules.
- No functional regressions caused by culture-sensitive parsing/formatting
  bugs (a common pitfall: `double.Parse`/`ToString` without
  `CultureInfo.InvariantCulture` on data that is not user-facing text,
  e.g. stored hex/RGB/HSL values, JSON payloads, API contracts).

---

## Open decisions to revisit before Stage E

- Translation vendor/tooling choice (human vs. MT-assisted).
- Whether `en-GB` truly needs a separate full translation pass or just a
  small set of spelling overrides on top of `en-US`.
- Whether backend API error messages shown raw in the UI (vs. wrapped by
  the Blazor host with a generic message) should be localized at all, or
  if the host should present a generic localized error and log the raw
  English backend message for support purposes only.
