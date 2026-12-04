# 🔐 Authentication, Authorization & Tenant Resolution — Status, Fixes, and Backlog

This document tracks the state of auth/authz across all service APIs as of the
current session. It exists because auth was partially implemented (only
`Platform.API` had real JWT auth) and that gap broke functional tests in CI
once it was assumed to be universal. Use this as the single source of truth
for what's done, what's fixed, and what's intentionally deferred.

## TL;DR — What was wrong

- Only **Platform.API** had real JWT bearer authentication + authorization.
- **HR.API, CRM.API, Finance.API** called `app.UseAuthorization()` with **no
  registered authentication scheme** and **no `[Authorize]` attributes**
  anywhere — i.e. authorization middleware was a silent no-op.
- `TenantResolutionMiddleware` (shared, in `BusinessAsUsual.Infrastructure`)
  was the component actually returning 401s in most cases — it requires a
  resolvable `CompanyId`/`TenantDb`, from either JWT claims or
  `X-Company-Id`/`X-Tenant-Db` headers — independent of real authentication.
- Several functional test projects (`CRM.Tests`, `Finance.Tests`) sent **no
  tenant headers at all**, so they were likely broken by tenant resolution
  even before any auth work landed.
- `UseAuthentication()` was either missing or placed **after**
  `TenantResolutionMiddleware`, meaning `context.User` claims could never be
  populated in time for tenant resolution to read them from claims.
- The JWT signing key was a placeholder string **committed directly in
  `appsettings.json`** for every service — a real secret-leak risk once bank
  data integrations happen.
- `CRM.API`, `Finance.API`, and `Platform.API` never called
  `ConfigLoader.LoadEnvironmentVariables()` at startup (unlike `HR.API`),
  so `.env.local`/`.env.ci`/AWS Secrets Manager values (including any new
  `JWT_SIGNING_KEY`) would never actually be loaded into the environment.

## What was fixed this session

1. **`backend/BusinessAsUsual.Infrastructure/Extensions/JwtAuthenticationExtensions.cs`** (new)
   - `AddSharedJwtAuthentication(configuration)` — registers JWT bearer auth
	 validated against the same `Jwt:Issuer`/`Jwt:Audience`/key used by
	 `Platform.API` to issue tokens, so one token is valid across every
	 service.
   - Sets a **fallback authorization policy requiring an authenticated user
	 by default** on every endpoint (instead of hand-adding `[Authorize]` to
	 every controller/action one by one).
   - The signing key is read from the `JWT_SIGNING_KEY` environment variable
	 first, falling back to `Jwt:Key` in config only if the env var isn't
	 set (local/dev convenience; should never be relied on in Production).

2. **Pipeline order fixed** in HR.API, CRM.API, Finance.API, Platform.API:
   `UseAuthentication()` now runs **before**
   `app.UseMiddleware<TenantResolutionMiddleware>()`, so claims-based tenant
   resolution actually has a populated `context.User` to read from.

3. **Public endpoints explicitly exempted** from the new default-auth
   fallback policy (`.AllowAnonymous()` / `[AllowAnonymous]`):
   - `/health` health-check endpoints (all services)
   - `/api/{module}/tenant-reset` dev/demo reseed endpoints (all services)
   - `TenantResetController` (HR, MVC-style controller equivalent)

4. **JWT config wired into HR.API, CRM.API, Finance.API** (previously only
   Platform.API had it): matching `Jwt:Issuer`/`Jwt:Audience`/`Jwt:Key`
   section added to each `appsettings.json`. Key placeholder renamed to
   `LOCAL_DEV_ONLY_SET_JWT_SIGNING_KEY_ENV_VAR_IN_PRODUCTION` to make clear
   it must never be used as-is in Production.

5. **JWT signing key moved toward environment-variable sourcing**:
   - `JwtAuthenticationExtensions.AddSharedJwtAuthentication` and
	 `Platform.Application.Services.AuthService.IssueToken` both now read
	 `JWT_SIGNING_KEY` from the environment first, matching the existing
	 `ConfigLoader` secrets pattern (`.env.local`/`.env.ci` locally, AWS
	 Secrets Manager in Production).
   - **Action still required by whoever owns deployment config**: add
	 `JWT_SIGNING_KEY` to the `.env.local`/`.env.ci` files (gitignored,
	 not present in this repo checkout) and to the
	 `BusinessAsUsual/Secrets` entry in AWS Secrets Manager referenced by
	 `ConfigLoader`.

6. **`ConfigLoader.LoadEnvironmentVariables()` call added** to `CRM.API`,
   `Finance.API`, and `Platform.API` `Program.cs` (HR.API already had it) —
   without this, none of the above env-var/secrets-manager sourcing
   actually takes effect at runtime.

7. **Test infrastructure**:
   - **`backend/BusinessAsUsual.Infrastructure/Testing/TestAuthHandler.cs`**
	 (new) — a fake `AuthenticationHandler` for functional tests. Always
	 authenticates the caller with configurable `CompanyId`/`UserId`/
	 `TenantDb` claims, settable via `X-Test-CompanyId`/`X-Test-UserId`/
	 `X-Test-TenantDb` request headers (defaults to fixed test GUIDs).
   - Wired into `HrApiFactory` (HR.Tests), and newly-created
	 `CrmApiFactory` (CRM.Tests) / `FinanceApiFactory` (Finance.Tests),
	 replacing raw `WebApplicationFactory<Program>` usage.
   - `LeadsApiTests` (CRM) and `InvoicesApiTests` (Finance) updated to use
	 the new factories **and** send `X-Company-Id`/`X-Tenant-Db` headers
	 (previously sent none — likely already broken independent of auth).
   - Added `BusinessAsUsual.Infrastructure` project references to
	 `HR.Tests.csproj`, `CRM.Tests.csproj`, `Finance.Tests.csproj`.

## Known-not-yet-done / explicitly deferred

These are real gaps, written down on purpose instead of fixed now, because
they're separate workstreams from "repair the broken CI tests":

- **No build/test run has been performed yet** to confirm all of the above
  compiles and actually passes. Treat everything above as implemented-but-
  unverified until a build/test run confirms it.
- **Sales.API, Inventory.API, LMS.API, ModuleRegistry.API, BusinessAsUsual.API**
  were not audited for the same gaps (missing auth, missing `ConfigLoader`
  call, tenant header-less tests). Assume they need the same treatment
  until checked.
- **`TimeClockController` (HR.API)** now requires authentication like every
  other endpoint via the fallback policy. If a physical time-clock device
  is going to call this endpoint directly (not through a logged-in web
  session), it will need its own credential type — see "Physical device
  auth" below. Not implemented yet.
- **RS256 (asymmetric) signing** — currently all services share one
  symmetric (HMAC) secret for both signing and validating tokens, meaning
  any compromised service holds a key capable of forging tokens for every
  other service. Should move to Platform.API holding an RSA private key
  (signs only) while every other service only has the public key
  (validates only, cannot mint tokens). Bigger blast radius: every
  service's config needs the public key instead of the shared secret, plus
  a key rotation strategy. Not started.
- **No token revocation** — JWTs are stateless and valid until natural
  expiry (currently 60 min). No way to immediately invalidate a
  stolen/leaked token or a terminated employee's session. Needs either a
  short-lived access token + revocable refresh token pair (stored
  server-side), or a denylist cache (e.g. Redis) checked per-request. Not
  started.
- **No MFA** — login is username/password only. Sensitive actions
  (payments, bank account changes, payroll runs) should eventually require
  step-up auth (TOTP/MFA) regardless of session validity. Not started.
- **No brute-force protection on login** — `AuthService`/`AuthController`
  have no visible rate limiting or lockout. Not started.
- **Bank credential handling** — if/when real bank connectivity is added,
  do **not** store raw bank account/routing/credentials. Use a
  tokenization provider (Plaid, Stripe, Finicity, etc.) so the app only
  ever holds a revocable token reference, not actual bank credentials.
  Not applicable yet (no real bank integration exists), but documented so
  it's considered before any such integration is built.
- **Audit logging tie-in** — `AuditLogService` exists in
  `BusinessAsUsual.Infrastructure.Platform.AuditLogs` but it was not
  confirmed whether sensitive financial actions (invoices, payments,
  payroll, bank transactions) actually invoke it. Needs a follow-up audit.

## Physical device auth (time clock) — design sketch, not implemented

Goal: let a physical time-clock device punch employees in/out
independently of any web user's JWT session, without giving the device a
real user's credentials.

Approach (ASP.NET Core supports multiple auth schemes side by side and
lets a policy accept any one of them):

```csharp
builder.Services.AddAuthentication() // no forced default scheme
	.AddJwtBearer("Bearer", options => { /* existing JWT config */ })
	.AddScheme<AuthenticationSchemeOptions, DeviceApiKeyHandler>("DeviceKey", _ => { });

builder.Services.AddAuthorization(options =>
{
	options.AddPolicy("WebOrDevice", policy =>
		policy.AddAuthenticationSchemes("Bearer", "DeviceKey")
			  .RequireAuthenticatedUser());
});
```

```csharp
[Authorize(Policy = "WebOrDevice")]
public class TimeClockController : ControllerBase { ... }
```

Design notes for when this gets built:
- Each physical device/location gets a provisioned **device API key or
  client certificate** (not a user's JWT), issued once during device setup
  and stored in a DB table tied to `CompanyId`/location.
- A custom `DeviceApiKeyHandler` validates the key against that store and
  builds a claims principal with `CompanyId` (+ a device identity, not a
  user identity) — this still flows correctly into
  `TenantResolutionMiddleware`, which only needs `CompanyId`/`TenantDb`
  claims, not a "real" user.
- Scope the device credential's authorization policy tightly (e.g. only
  `POST /api/hr/timeclock/punch`) so a leaked device key can't be used to
  reach payroll, invoices, employee records, etc.
- Device key rotation/revocation (lost/stolen device) then doesn't affect
  any human user's session, and vice versa.
- Needs: a `DeviceCredential` store/table, an admin UI/endpoint to
  issue/revoke device keys, and the `DeviceApiKeyHandler` itself. Not
  started — treat as its own feature, not a blocker for the current CI
  auth-test fix.

## Files touched this session (for quick reference)

- `backend/BusinessAsUsual.Infrastructure/Extensions/JwtAuthenticationExtensions.cs` (new)
- `backend/BusinessAsUsual.Infrastructure/Testing/TestAuthHandler.cs` (new)
- `backend/BusinessAsUsual.Infrastructure/BusinessAsUsual.Infrastructure.csproj` (added JwtBearer package ref)
- `services/HR/HR.API/Program.cs`, `appsettings.json`
- `services/HR/HR.API/Controllers/TenantResetController.cs` (`[AllowAnonymous]`)
- `services/CRM/CRM.API/Program.cs`, `appsettings.json`
- `services/Finance/Finance.API/Program.cs`, `appsettings.json`
- `services/Platform/Platform.API/Program.cs`, `appsettings.json` (refactored to use shared extension)
- `services/Platform/Platform.Application/Services/AuthService.cs` (env-var signing key)
- `services/HR/HR.Tests/Functional/HrApiFactory.cs` (TestAuthHandler wiring)
- `services/CRM/CRM.Tests/Functional/CrmApiFactory.cs` (new)
- `services/Finance/Finance.Tests/Functional/FinanceApiFactory.cs` (new)
- `services/CRM/CRM.Tests/Functional/LeadsApiTests.cs` (tenant headers + new factory)
- `services/Finance/Finance.Tests/Functional/InvoicesApiTests.cs` (tenant headers + new factory)
- `services/HR/HR.Tests/HR.Tests.csproj`, `services/CRM/CRM.Tests/CRM.Tests.csproj`,
  `services/Finance/Finance.Tests/Finance.Tests.csproj` (added Infrastructure project ref)

## Next steps (recommended order)

1. Build the solution; fix any compile errors from the above changes.
2. Run HR.Tests, CRM.Tests, Finance.Tests functional suites; confirm green.
3. Audit Sales.API, Inventory.API, LMS.API, ModuleRegistry.API,
   BusinessAsUsual.API for the same gaps (auth, pipeline order,
   `ConfigLoader` call, tenant-header-less tests) and apply the same fix
   pattern.
4. Set `JWT_SIGNING_KEY` in actual `.env.local`/`.env.ci`/AWS Secrets
   Manager so the env-var sourcing isn't silently falling back to the
   placeholder.
5. Revisit the "Known-not-yet-done" list above as dedicated follow-up
   work items (RS256, token revocation, MFA, device auth, bank
   tokenization, audit logging audit) — not blockers for today's CI fix.
