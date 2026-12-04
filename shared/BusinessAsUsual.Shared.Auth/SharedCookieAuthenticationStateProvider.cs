using System.Security.Claims;
using BusinessAsUsual.Application.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace BusinessAsUsual.Shared.Auth;

/// <summary>
/// Generic <see cref="AuthenticationStateProvider"/> for standalone service apps (LMS.Web,
/// HR.Web, CRM.Web, etc.) that only need to read the shared cookie principal established by the
/// shell's <c>/account/login</c> endpoint - unlike the shell itself, these apps do not issue the
/// cookie, they only consume it.
/// <para>
/// As with <c>CookieAuthenticationStateProvider</c> in the shell, the <see cref="HttpContext"/>
/// carrying the authenticated <see cref="ClaimsPrincipal"/> is only available during the
/// circuit's initial HTTP request (prerender/first connection), so the resulting
/// <see cref="AuthenticationState"/> is captured once here at circuit start and reused for the
/// lifetime of the circuit.
/// </para>
/// </summary>
public class SharedCookieAuthenticationStateProvider : AuthenticationStateProvider
{
    private readonly AuthenticationState _authenticationState;

    public SharedCookieAuthenticationStateProvider(
        IHttpContextAccessor httpContextAccessor,
        IAccessTokenAccessor? accessTokenAccessor = null)
    {
        var httpContextUser = httpContextAccessor.HttpContext?.User;
        var isAuthenticated = httpContextUser?.Identity?.IsAuthenticated == true;

        _authenticationState = new AuthenticationState(
            isAuthenticated ? httpContextUser! : new ClaimsPrincipal(new ClaimsIdentity()));

        // Eagerly seed the AsyncLocal-backed access token accessor here, in the constructor of a
        // service Blazor guarantees to resolve within the *actual* prerender/circuit request
        // scope (it always resolves the registered AuthenticationStateProvider early to compute
        // cascading auth state before rendering any component). This mirrors TenantContext's
        // defaultTenant pattern but anchors it to a service that is reliably constructed in the
        // correct scope - unlike BearerTokenPropagationHandler/IAccessTokenAccessor itself, which
        // IHttpClientFactory constructs from its own internal, unrelated DI scope (see
        // TenantPropagationHandler's remarks). Without this, a page-load API call fired from
        // OnInitializedAsync during the static prerender pass - before any SignalR circuit opens
        // and therefore before SharedAccessTokenCircuitHandler.OnCircuitOpenedAsync ever runs -
        // would see IAccessTokenAccessor.Current as null and be rejected with 401 by the
        // downstream API's JWT fallback authorization policy.
        // IAccessTokenAccessor is optional here: hosts that have no JWT-protected API calls
        // (e.g. LMS.Web) only use this provider for cookie identity and never register the JWT
        // bridge at all.
        if (isAuthenticated && accessTokenAccessor is not null)
        {
            accessTokenAccessor.Current = httpContextUser!.GetAccessToken();
        }
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(_authenticationState);
    }
}

/// <summary>
/// Convenience accessors for pulling BusinessAsUsual-specific claims (employee id, company id,
/// etc.) out of a <see cref="ClaimsPrincipal"/>, for use by service apps that need "who is the
/// current learner/employee" without re-implementing claim parsing everywhere.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Returns the signed-in user's linked HR employee id (<see cref="SharedAuthDefaults.EmployeeIdClaimType"/>),
    /// or <c>null</c> if the user is unauthenticated or has no linked employee record.
    /// </summary>
    public static Guid? GetEmployeeId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(SharedAuthDefaults.EmployeeIdClaimType)?.Value;
        return Guid.TryParse(value, out var employeeId) ? employeeId : null;
    }

    /// <summary>Returns the signed-in user's active company/tenant id, or <c>null</c> if absent.</summary>
    public static Guid? GetCompanyId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(SharedAuthDefaults.CompanyIdClaimType)?.Value;
        return Guid.TryParse(value, out var companyId) ? companyId : null;
    }

    /// <summary>Returns the signed-in user's active tenant database name, or <c>null</c> if absent.</summary>
    public static string? GetTenantDbName(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(SharedAuthDefaults.TenantDbClaimType)?.Value;
    }

    /// <summary>
    /// Returns the raw Platform-issued JWT stashed in the shared auth cookie
    /// (<see cref="SharedAuthDefaults.AccessTokenClaimType"/>), or <c>null</c> if absent/unauthenticated.
    /// Used to initialize the per-circuit <c>IAccessTokenAccessor</c> so outgoing calls to
    /// JWT-protected service APIs can forward it as a bearer token.
    /// </summary>
    public static string? GetAccessToken(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(SharedAuthDefaults.AccessTokenClaimType)?.Value;
    }
}
