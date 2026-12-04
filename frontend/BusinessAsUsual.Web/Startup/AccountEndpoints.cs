using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BusinessAsUsual.Web.Startup
{
    /// <summary>
    /// Maps the real cookie sign-in/sign-out endpoints. A Blazor Server circuit cannot call
    /// <c>HttpContext.SignInAsync</c>/<c>SignOutAsync</c> directly (there is no real
    /// request/response outside of the initial connection), so the login widget on
    /// <c>Home.razor</c> (the splash page at <c>/</c>) posts a normal (non-Blazor) HTML form
    /// to <c>/account/login</c>, which verifies credentials via Platform's
    /// <see cref="Platform.Application.Interfaces.IAuthService"/>, issues the cookie from the
    /// resulting JWT's claims, and redirects back into the app.
    /// </summary>
    internal static class AccountEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapPost("/account/login", async (
                HttpContext httpContext,
                [Microsoft.AspNetCore.Mvc.FromForm] string username,
                [Microsoft.AspNetCore.Mvc.FromForm] string password,
                [Microsoft.AspNetCore.Mvc.FromForm] Guid companyId,
                [Microsoft.AspNetCore.Mvc.FromForm] string companyName,
                [Microsoft.AspNetCore.Mvc.FromForm] string tenantDbName,
                [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
                Platform.Application.Interfaces.IAuthService authService,
                ITenantContext tenantContext,
                TenantDatabaseResetService tenantResetService) =>
            {
                var result = await authService.LoginAsync(new Platform.Application.DTOs.LoginRequestDto
                {
                    Username = username,
                    Password = password,
                    CompanyId = companyId
                });

                if (result == null)
                {
                    return Results.Redirect($"/?error=1{(string.IsNullOrEmpty(returnUrl) ? "" : $"&returnUrl={Uri.EscapeDataString(returnUrl)}")}");
                }

                // Apply the selected tenant for this request and refresh all correlating module
                // "tenant" databases so the demo always starts from a clean, fully-populated
                // dataset (no stale/empty tables). Must happen here (server-side, pre-redirect)
                // rather than in the old Blazor circuit, since a full page navigation discards
                // that circuit and starts a new one once the cookie redirect completes.
                tenantContext.SetContext(companyId, tenantDbName);
                await tenantResetService.ResetAllAsync(companyId, tenantDbName);

                var claims = new List<System.Security.Claims.Claim>
                {
                    new(System.Security.Claims.ClaimTypes.Name, result.User.Username),
                    new(System.Security.Claims.ClaimTypes.NameIdentifier, result.User.Id.ToString()),
                    new(System.Security.Claims.ClaimTypes.Email, result.User.Email),
                    new(System.Security.Claims.ClaimTypes.Role, result.User.Roles.Count > 0 ? result.User.Roles[0].Name : "User"),
                    new("FullName", result.User.FullName),
                    new(BusinessAsUsual.Shared.Auth.SharedAuthDefaults.CompanyIdClaimType, companyId.ToString()),
                    new(BusinessAsUsual.Shared.Auth.SharedAuthDefaults.CompanyNameClaimType, companyName),
                    new(BusinessAsUsual.Shared.Auth.SharedAuthDefaults.TenantDbClaimType, tenantDbName),
                    // Preserve the Platform-issued JWT inside the shared (encrypted) auth cookie
                    // so BearerTokenPropagationHandler can forward it as "Authorization: Bearer"
                    // on outgoing calls to JWT-protected service APIs (HR.API, Finance.API, ...),
                    // which require real bearer auth and reject cookie-only/tenant-header-only
                    // requests with 401. See docs/JWT_AUTHENTICATION.md.
                    new(BusinessAsUsual.Shared.Auth.SharedAuthDefaults.AccessTokenClaimType, result.Token)
                };

                // Carry the linked HR employee id (if any) as its own claim so standalone
                // service apps (e.g. LMS.Web) can resolve "who is the current learner" from the
                // shared cookie alone, without an extra round-trip back to Platform.
                if (result.User.EmployeeId.HasValue)
                {
                    claims.Add(new System.Security.Claims.Claim(
                        BusinessAsUsual.Shared.Auth.SharedAuthDefaults.EmployeeIdClaimType,
                        result.User.EmployeeId.Value.ToString()));
                }

                claims.AddRange(result.Permissions.Select(p => new System.Security.Claims.Claim("permission", p)));

                var identity = new System.Security.Claims.ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new System.Security.Claims.ClaimsPrincipal(identity);

                await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new Microsoft.AspNetCore.Authentication.AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = result.ExpiresAt
                });

                return Results.Redirect(string.IsNullOrEmpty(returnUrl) ? "/dashboard" : returnUrl);
            }).DisableAntiforgery();

            app.MapGet("/account/logout", async (HttpContext httpContext) =>
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/");
            });

            app.MapPost("/account/logout", async (HttpContext httpContext) =>
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/");
            }).DisableAntiforgery();
        }
    }
}
