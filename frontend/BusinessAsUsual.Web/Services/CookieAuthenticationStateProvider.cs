using System.Security.Claims;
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

    public CookieAuthenticationStateProvider(IHttpContextAccessor httpContextAccessor, AuthenticationService authService)
    {
        var httpContextUser = httpContextAccessor.HttpContext?.User;
        var isAuthenticated = httpContextUser?.Identity?.IsAuthenticated == true;

        _authenticationState = new AuthenticationState(isAuthenticated ? httpContextUser! : new ClaimsPrincipal(new ClaimsIdentity()));

        if (isAuthenticated)
        {
            PopulateAuthenticationService(authService, httpContextUser!);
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

        authService.Login(
            username: username,
            email: email,
            fullName: fullName,
            role: role,
            companyId: companyId,
            companyName: companyName,
            tenantDbName: tenantDbName);
    }
}
