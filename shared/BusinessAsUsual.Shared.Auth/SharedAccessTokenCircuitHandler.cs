using BusinessAsUsual.Application.Services;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;

namespace BusinessAsUsual.Shared.Auth
{
    /// <summary>
    /// Reusable circuit handler for standalone module web apps (HR.Web, Finance.Web, CRM.Web,
    /// LMS.Web, etc.) that re-asserts the current circuit's Platform-issued JWT - preserved in
    /// the shared auth cookie's <see cref="SharedAuthDefaults.AccessTokenClaimType"/> claim by
    /// the shell's <c>/account/login</c> endpoint - into the singleton
    /// <see cref="IAccessTokenAccessor"/> on every inbound circuit activity.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Register with:
    /// <code>
    /// builder.Services.AddSingleton&lt;IAccessTokenAccessor, AccessTokenAccessor&gt;();
    /// builder.Services.AddScoped&lt;SharedAccessTokenCircuitHandler&gt;();
    /// builder.Services.AddScoped&lt;CircuitHandler&gt;(sp =&gt;
    ///     sp.GetRequiredService&lt;SharedAccessTokenCircuitHandler&gt;());
    /// </code>
    /// then attach <c>BearerTokenPropagationHandler</c> to any HttpClient that calls a
    /// JWT-protected API.
    /// </para>
    /// <para>
    /// Mirrors <c>TenantContextCircuitHandler</c>'s design: the AsyncLocal-backed accessor only
    /// flows through the logical call chain of whichever dispatch set it, so it must be
    /// re-asserted on every inbound circuit activity (not just circuit-open) or later
    /// component-driven API calls (OnInitializedAsync, button clicks, timers) would see no token
    /// and be rejected with 401 by the downstream API's JWT fallback authorization policy. See
    /// <c>docs/JWT_AUTHENTICATION.md</c> for the full architecture.
    /// </para>
    /// </remarks>
    public class SharedAccessTokenCircuitHandler : CircuitHandler
    {
        private readonly IAccessTokenAccessor _accessTokenAccessor;
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Cached once per circuit, at a point where a real HttpContext (and therefore the
        // cookie-backed ClaimsPrincipal) is actually available - see remarks below.
        private string? _cachedToken;

        public SharedAccessTokenCircuitHandler(
            IAccessTokenAccessor accessTokenAccessor,
            IHttpContextAccessor httpContextAccessor)
        {
            _accessTokenAccessor = accessTokenAccessor;
            _httpContextAccessor = httpContextAccessor;
        }

        private string? ResolveTokenFromCookie()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            return user?.Identity?.IsAuthenticated == true
                ? user.GetAccessToken()
                : null;
        }

        public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // HttpContext is available here (circuit-open happens during the initial real HTTP
            // request/prerender), so this is the only reliable place to resolve the cookie claim.
            _cachedToken = ResolveTokenFromCookie();
            _accessTokenAccessor.Current = _cachedToken;
            return base.OnCircuitOpenedAsync(circuit, cancellationToken);
        }

        public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            // Reconnection after a dropped SignalR connection also carries a real HttpContext
            // (it is itself an HTTP request that gets upgraded), so refresh the cached token here
            // too in case the cookie was renewed/changed since the circuit originally opened.
            _cachedToken = ResolveTokenFromCookie();
            _accessTokenAccessor.Current = _cachedToken;
            return base.OnConnectionUpAsync(circuit, cancellationToken);
        }

        public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
            Func<CircuitInboundActivityContext, Task> next)
        {
            return async context =>
            {
                // IMPORTANT: do NOT call ResolveTokenFromCookie() here. Ordinary circuit activity
                // (button clicks, timers, JS interop callbacks) is dispatched over the existing
                // SignalR connection with no backing HttpContext, so HttpContext would be null and
                // this would silently null out the token right before any HttpClient call the
                // activity triggers - the exact cause of 401s on button-driven calls (e.g. the
                // footer time-clock widget's punch button) despite the token being set correctly
                // at circuit-open. Re-assert the value cached above instead, which survives for
                // the lifetime of the circuit.
                _accessTokenAccessor.Current = _cachedToken;
                await next(context);
            };
        }
    }
}
