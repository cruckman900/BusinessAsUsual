# Mining Module Roadmap / Checklist

This document tracks planned enhancements to the Mining module (`services/Mining`) beyond
the initial CRUD implementation (Extraction Sites, Material Extraction, Equipment, Safety
Incidents, and the Logistics integration events). Work is tackled **one category at a time**,
in order. After each category is implemented, stop for manual testing before moving to the
next.

Legend: `[ ]` not started · `[~]` in progress · `[x]` done

---

## 1. Compliance & Environmental — ✅ Done (tested in shell + standalone Mining.Web)
- [x] Environmental monitoring readings (water discharge, air quality/dust, tailings pond levels) per site
- [x] Permits & licensing tracking (site operating permits, expiration dates, renewal workflow)
- [x] Regulatory incident classification (MSHA/OSHA-style codes, lost-time injury tracking) on Safety Incidents
- [x] Exportable regulatory report formats (CSV export for readings, permits, and safety incidents)
- [x] Audit trail (`MiningAuditLogEntry` + API endpoints for create/status-change/delete on Safety Incidents, Environmental Readings, and Permits; no dedicated Blazor audit page yet — read via `/api/mining/audit-log` endpoints)

## 2. Maintenance & Asset Lifecycle — ✅ Done (tested in shell + standalone Mining.Web)
- [x] Maintenance work orders tied to Equipment (scheduled/unscheduled, parts used, labor hours, cost)
- [x] Full inspection history log (inspector, checklist results, pass/fail) beyond Last/NextInspectionDate
- [x] Downtime tracking & MTBF/MTTR metrics
- [x] Equipment utilization / engine-hours or odometer tracking
- [x] Parts inventory integration (maintenance consumes tracked parts via Inventory module) — publish/handler
      wiring is in place (`MaintenancePartsConsumedIntegrationEvent`), but see the cross-process event bus
      caveat in the Working Agreement below: actual stock decrement is not guaranteed across separate
      Mining.API/Inventory.API processes until that gap is addressed.

## 3. Production & Yield Analytics
- [ ] Production targets vs. actuals (daily/weekly/monthly tonnage per site, variance reporting)
- [ ] Grade/quality trending charts over time per site/material
- [ ] Shift-based production logging (crew/shift instead of just a timestamp)
- [ ] Yield/recovery rate (raw tons extracted vs. processed/saleable tons)

## 4. Workforce & Shift Management
- [ ] Shift scheduling (crews, shift patterns, assigned equipment per shift)
- [ ] Operator certification tracking (link HR employee certifications to equipment types)
- [ ] Safety training compliance tie-in with LMS module (required courses before site assignment)

## 5. Logistics & Supply Chain
- [ ] Shipment status feedback loop (Logistics → Mining event when shipment completes, auto-marks `ShippedAtUtc`)
- [ ] Site-to-port/processing-facility destination routing per batch

## 6. Financial / Costing
- [ ] Cost-per-ton tracking (equipment + labor + consumables tied to extraction batches)
- [ ] Royalty / severance tax calculations (integration with Finance module)

## 7. Geospatial
- [ ] Map view of all extraction sites (Leaflet/Google Maps embed), color-coded by status, using existing Latitude/Longitude
- [ ] Reserve depletion tracking (decrement `EstimatedReserveTons` as extractions occur)
- [ ] Reserve depletion forecast/alert when reserves run low

## 8. Dashboard / Reporting Enhancements
- [ ] Formal equipment recall workflow (status + tracking of repair/replacement completion) following High/Critical incidents
- [ ] CSV/PDF export for safety incidents, production, and compliance (mirroring HR's `IExportService` pattern)
- [ ] Charts on Mining dashboard (production trends, incident trends, equipment status breakdown) using ApexCharts (already referenced by the shell)

---

## Working Agreement
- Tackle categories **in order** (1 → 8).
- Stop at the end of each category for manual testing in the running app.
- After testing, this document gets updated (checked off items, notes on deviations) before
  moving to the next category.
- Cross-module integrations (Logistics, Inventory, HR, LMS, Finance) should follow the existing
  event-driven pattern (`IEventBus` + integration events in `BusinessAsUsual.Core.Events.Integration`),
  consistent with `MaterialReadyForTransportIntegrationEvent` and `SafetyIncidentReportedIntegrationEvent`.
- **New embedded module checklist:** when adding a new Mining application service, remember there are
  **three** separate DI registration points that must all be updated together, or you'll get a
  runtime `Unable to resolve service` error in whichever host you forgot:
  1. `services/Mining/Mining.API/Program.cs` (standalone API)
  2. `services/Mining/Mining.Web/Program.cs` (standalone Blazor host, used for iframe embedding/testing)
  3. `frontend/BusinessAsUsual.Web/Program.cs` → `RegisterMiningModuleServices` (embedded shell)
- **Tooling note:** if file-read/search tools return truncated or stale content (seen with large
  Razor files getting capped at ~136 lines) and an edit keeps failing to match, it's faster and more
  reliable for the user to paste the actual current file contents directly rather than the agent
  repeatedly guessing at the text to match.
- **⚠️ Known issue: cross-process event bus does not deliver events across separate API hosts.**
  Every service (Mining.API, Mining.Web, Inventory.API, Sales.API, etc.) currently registers the
  event bus via `AddInProcessEventBus()`, which uses an in-memory `Channel<IntegrationEvent>` that
  only dispatches to handlers registered in the **same process**. This means:
  - `OrderShippedIntegrationEvent` (Sales → Inventory) and the new `MaintenancePartsConsumedIntegrationEvent`
    (Mining → Inventory) will **not** be delivered when Sales.API/Mining.API and Inventory.API run as
    separate standalone processes — the publish succeeds but no handler ever receives it.
  - The embedded shell (`frontend/BusinessAsUsual.Web`) runs Mining in-process, but does **not**
    currently register any `IIntegrationEventHandler<T>` implementations at all (verified by searching
    for `IIntegrationEventHandler<OrderShippedIntegrationEvent>` registrations in the shell `Program.cs`
    — none found). So even in the single-process shell, Inventory-side handlers never run.
  - A broker-backed implementation already exists (`MassTransitEventBus` + `AddEventBus(configuration,
    builder => builder.AddHandler<TEvent, THandler>())` in `EventBusServiceCollectionExtensions`), toggled
    via `EventBus:Provider=Broker` config with RabbitMQ settings, but **no service currently uses it** —
    every host still calls `AddInProcessEventBus()` directly instead of `AddEventBus(...)`.
  - **This is a pre-existing, module-wide gap, not something introduced by Category 2.** Fixing it
    properly requires migrating Mining.API, Mining.Web, Inventory.API, Sales.API (and the shell) from
    `AddInProcessEventBus()` to `AddEventBus(...)` with `AddHandler<TEvent, THandler>()` declarations,
    and standing up/configuring a RabbitMQ broker (or equivalent) for non-shell, multi-process deployments.
  - **Decision for now:** out of scope for Category 2. Mining's `MaintenancePartsConsumedIntegrationEvent`
    publish code and the Inventory handler registration are left in place (consistent with the existing
    `OrderShippedIntegrationEvent` pattern) so the wiring is ready once the broader event-bus fix lands,
    but **do not rely on parts-consumed stock decrement actually happening** until this is addressed.
