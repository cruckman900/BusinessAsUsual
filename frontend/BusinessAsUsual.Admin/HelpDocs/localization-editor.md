# Localization Editor

The Localization Editor (`/admin/localization`) is an Admin-only tool for authoring translation
strings directly into the solution's `.resx` localization catalogs.

## What it does

- **Module** dropdown — choose which catalog to edit:
  - Main Shell (BusinessAsUsual.Web) — Shared Resources
  - CRM.Web — Shared Resources
  - Shared UI (BusinessAsUsual.Shared.UI) — Shared Resources
  - Shared UI (BusinessAsUsual.Shared.UI) — MudBlazor Overrides
- **Destination Language** dropdown — choose which culture file to translate into
  (en-GB, es, fr, de, it, pt-BR, ja, zh-CN, ko). English (en-US) is always shown read-only as the
  baseline and is never a translation target.
- Each row shows the resource **key**, its **English value**, and an editable **translation**
  textbox for the selected culture. Untranslated keys show up with an empty box.
- **Search** filters by key, English text, or current translation.
- Large catalogs are **paged** (25 keys per page).
- Nothing is written to disk until you check **"I understand this will overwrite the source
  `.resx` file..."** and click **Save to source file**.

## How saving works

- Saving writes directly to the destination culture's `.resx` file on disk
  (e.g. `SharedResources.fr.resx`), via XML edit — the English baseline file is never modified.
- If the destination file doesn't exist yet for that catalog/culture, it is created.
- Clearing a translation back to blank and saving removes that key from the destination file
  (so it correctly falls back to English at runtime) rather than persisting an empty string.
- Only the keys shown/edited on the current page are affected; other pages/keys are left as-is.

## ⚠️ Restart required

Translation lookups (`IStringLocalizer`, `ResourceManager`) are backed by compiled satellite
resource assemblies that are cached at application startup. **Saving a translation here does not
take effect in any running application** — including this Admin app's own UI strings — until the
affected application(s) are rebuilt and restarted/redeployed.

## Adding a new catalog

New catalogs can be added to the `KnownCatalogs` list in
`Services/Localization/ResxLocalizationService.cs` by specifying the display name, the relative
directory (from the repository root) containing the `.resx` family, the shared file-name prefix
(e.g. `SharedResources`), and the base culture code (normally `en-US`).
