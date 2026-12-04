using BusinessAsUsual.Application.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Infrastructure.Data;

namespace BusinessAsUsual.Shared.Auth;

/// <summary>
/// Configures a single, shared cookie-authentication scheme (name, data-protection key ring,
/// cookie options) that every BusinessAsUsual host - the shell (<c>BusinessAsUsual.Web</c>) and
/// each standalone service app (e.g. <c>LMS.Web</c>, <c>HR.Web</c>, <c>CRM.Web</c>) - can call so
/// a user who signs in once at the shell stays signed in when redirected into any service app
/// running under the same parent hostname.
/// <para>
/// The cookie itself (<see cref="SharedAuthDefaults.CookieName"/>) is a host-only cookie (no
/// explicit <c>Domain</c>), matching the existing culture-cookie convention already used across
/// these apps - cookie domain-matching ignores port per RFC 6265, so this works out of the box
/// for every app hosted on the same hostname regardless of port.
/// </para>
/// <para>
/// The actual secret that makes the cookie's encrypted payload portable across processes is the
/// ASP.NET Core Data Protection key ring, which is persisted to the shared Platform database via
/// <see cref="PlatformDbContext"/> (which implements <c>IDataProtectionKeyContext</c>) and tagged
/// with a shared application name, so every host unprotects the cookie using the same keys.
/// </para>
/// </summary>
public static class SharedCookieAuthExtensions
{
    /// <summary>
    /// Registers the shared cookie authentication scheme and shared data-protection key ring.
    /// Must be called after <c>AddPlatformDbContext</c> (or any registration of
    /// <see cref="PlatformDbContext"/>) since the key ring is persisted through that context.
    /// </summary>
    public static IServiceCollection AddSharedCookieAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDataProtection()
            .SetApplicationName(SharedAuthDefaults.DataProtectionApplicationName)
            .PersistKeysToDbContext<PlatformDbContext>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                options.Cookie.Name = SharedAuthDefaults.CookieName;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;

                // These apps are Blazor Server circuits, not traditional MVC page apps; a
                // redirect-to-login-page response for an unauthenticated API/circuit request is
                // rarely what's wanted. Hosts that need a real login page (the shell) configure
                // their own LoginPath via the /account/login minimal API endpoint instead of
                // relying on this default challenge behavior.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            });

        services.AddAuthorization();

        return services;
    }

    /// <summary>
    /// Registers <see cref="IAccessTokenAccessor"/> so the Platform-issued JWT preserved in the
    /// shared auth cookie is available to <c>BearerTokenPropagationHandler</c> immediately -
    /// including during the very first <c>OnInitializedAsync</c> pass of an
    /// <c>@rendermode InteractiveServer</c> component, which prerenders once *before* any
    /// SignalR circuit exists (and therefore before
    /// <see cref="SharedAccessTokenCircuitHandler.OnCircuitOpenedAsync"/> ever runs).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors <c>TenantContext</c>'s <c>defaultTenant</c> constructor parameter: this is
    /// registered Scoped (not Singleton) specifically so a fresh instance is constructed for
    /// every circuit/request scope, and its constructor eagerly reads the cookie-authenticated
    /// <see cref="System.Security.Claims.ClaimsPrincipal"/> off <see cref="IHttpContextAccessor"/>
    /// - which is only available during that initial prerender HTTP request - and seeds the
    /// AsyncLocal-backed token immediately. Without this, a page-load API call made from
    /// <c>OnInitializedAsync</c> during prerender would see <c>IAccessTokenAccessor.Current</c>
    /// as <c>null</c> and be rejected with 401 by the downstream API's JWT fallback
    /// authorization policy, even though the token becomes available moments later once
    /// <see cref="SharedAccessTokenCircuitHandler"/> fires on circuit-open - the JWT equivalent
    /// of the tenant-header "flash of dashboard then error page" symptom.
    /// </para>
    /// <para>
    /// Must be paired with <see cref="SharedAccessTokenCircuitHandler"/>, which continues to
    /// re-assert the cached token on every subsequent circuit activity (button clicks, timers,
    /// reconnects), since those have no backing <see cref="HttpContext"/> of their own.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddSharedAccessTokenAccessor(this IServiceCollection services)
    {
        services.AddScoped<IAccessTokenAccessor>(sp =>
        {
            var accessor = new AccessTokenAccessor();

            var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
            var user = httpContextAccessor?.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)

            {
                accessor.Current = user.GetAccessToken();
            }

            return accessor;
        });

        return services;
    }
}
