using System.Security.Claims;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Shared.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace BusinessAsUsual.Web.Services;

/// <summary>
/// Authentication state provider backed by the real ASP.NET Core authentication cookie
/// (see <c>/account/login</c> and <c>/account/logout</c> minimal API endpoints in
/// <c>Program.cs</c>, which perform the actual <c>HttpContext.SignInAsync</c>/<c>SignOutAsync</c>
/// calls against a Platform-issued JWT's claims). This replaces the previous
/// <c>CustomAuthenticationStateProvider</c>, which trusted an in-memory session with no real
/// credential verification.
/// <para>
/// The <see cref="HttpContext"/> carrying the cookie-authenticated <see cref="ClaimsPrincipal"/>
/// is only available while the circuit's initial HTTP request is alive (i.e. during
/// prerendering/first connection), so the resulting principal - and a matching
/// <see cref="AuthenticationService.UserSession"/> populated from its claims for pages that
/// still depend on that service - are captured once here at circuit start and reused for the
/// lifetime of the circuit.
/// </para>
/// </summary>
public class CookieAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly AuthenticationState _authenticationState;

    public CookieAuthenticationStateProvider(
        IHttpContextAccessor httpContextAccessor,
        AuthenticationService authService,
        IAccessTokenAccessor? accessTokenAccessor = null)
    {
        var httpContextUser = httpContextAccessor.HttpContext?.User;
        var isAuthenticated = httpContextUser?.Identity?.IsAuthenticated == true;

        _authenticationState = new AuthenticationState(isAuthenticated ? httpContextUser! : new ClaimsPrincipal(new ClaimsIdentity()));

        if (isAuthenticated)
        {
            PopulateAuthenticationService(authService, httpContextUser!);

            // Eagerly seed the AsyncLocal-backed access token accessor here, in the constructor
            // of a service Blazor guarantees to resolve within the actual prerender/circuit
            // request scope (it always resolves the registered AuthenticationStateProvider early
            // to compute cascading auth state before rendering any component). This mirrors
            // TenantContext's defaultTenant pattern but anchors it to a service that is reliably
            // constructed in the correct scope - unlike BearerTokenPropagationHandler/
            // IAccessTokenAccessor itself, which IHttpClientFactory constructs from its own
            // internal, unrelated DI scope. Without this, a page-load API call fired from
            // OnInitializedAsync during the static prerender pass - before any SignalR circuit
            // opens and therefore before SharedAccessTokenCircuitHandler.OnCircuitOpenedAsync
            // ever runs - would see IAccessTokenAccessor.Current as null and be rejected with
            // 401 by the downstream API's JWT fallback authorization policy.
            if (accessTokenAccessor is not null)
            {
                accessTokenAccessor.Current = httpContextUser!.GetAccessToken();
            }
        }
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(_authenticationState);
    }

    /// <summary>
    /// Bridges the cookie principal's claims into <see cref="AuthenticationService"/>'s
    /// in-memory <see cref="UserSession"/> so existing pages (UserMenu, TenantDisplay,
    /// Settings, Profile, etc.) that were built against <see cref="AuthenticationService"/>
    /// continue to work without modification.
    /// </summary>
    private static void PopulateAuthenticationService(AuthenticationService authService, ClaimsPrincipal user)
    {
        var username = user.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        var email = user.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;
        var fullName = user.FindFirst("FullName")?.Value ?? username;
        var role = user.FindFirst(ClaimTypes.Role)?.Value ?? "User";
        var companyIdClaim = user.FindFirst("company_id")?.Value;
        var companyId = Guid.TryParse(companyIdClaim, out var parsedCompanyId)
            ? parsedCompanyId
            : AuthenticationService.DefaultCompanyId;
        var companyName = user.FindFirst("company_name")?.Value ?? AuthenticationService.DefaultCompanyName;
        var tenantDbName = user.FindFirst("tenant_db")?.Value ?? AuthenticationService.DefaultTenantDbName;
        var employeeIdClaim = user.FindFirst(SharedAuthDefaults.EmployeeIdClaimType)?.Value;
        var employeeId = Guid.TryParse(employeeIdClaim, out var parsedEmployeeId)
            ? parsedEmployeeId
            : (Guid?)null;

        authService.Login(
            username: username,
            email: email,
            fullName: fullName,
            role: role,
            companyId: companyId,
            companyName: companyName,
            tenantDbName: tenantDbName,
            employeeId: employeeId);
    }
}
