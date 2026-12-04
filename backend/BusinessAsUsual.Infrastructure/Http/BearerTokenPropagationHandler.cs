using System.Net.Http.Headers;
using BusinessAsUsual.Application.Services;

namespace BusinessAsUsual.Infrastructure.Http
{
    /// <summary>
    /// A <see cref="DelegatingHandler"/> that attaches the current circuit/request's
    /// Platform-issued JWT (see <see cref="IAccessTokenAccessor"/>) as an
    /// <c>Authorization: Bearer</c> header to every outgoing HTTP request made through a
    /// named/typed <see cref="HttpClient"/>.
    /// <para>
    /// Shell and standalone module web apps (BusinessAsUsual.Web, HR.Web, Finance.Web, etc.)
    /// authenticate users via the shared cookie scheme (<c>SharedCookieAuthExtensions</c>), not
    /// JWT bearer tokens. Service APIs (HR.API, Finance.API, ...), on the other hand, register
    /// <c>AddSharedJwtAuthentication</c> with a fallback <c>RequireAuthenticatedUser()</c>
    /// authorization policy - they only understand JWT bearer tokens and reject everything else
    /// with 401, even requests that carry a perfectly valid shell auth cookie and correct tenant
    /// headers. This handler is the bridge: it forwards the same JWT that was originally issued
    /// by Platform's <c>AuthService</c> at login and preserved inside the shared cookie (see
    /// <c>SharedAuthDefaults.AccessTokenClaimType</c>), so downstream API calls satisfy both the
    /// tenant-resolution middleware (via <c>TenantPropagationHandler</c>) and JWT bearer auth.
    /// </para>
    /// <para>
    /// Register via <c>builder.Services.AddTransient&lt;BearerTokenPropagationHandler&gt;()</c>
    /// and attach with <c>.AddHttpMessageHandler&lt;BearerTokenPropagationHandler&gt;()</c>
    /// alongside <see cref="TenantPropagationHandler"/> on every named/typed <see cref="HttpClient"/>
    /// that calls a JWT-protected downstream service API. If no token is available (e.g. an
    /// anonymous/pre-login call), no header is added and the request proceeds unmodified - the
    /// downstream API's fallback authorization policy will reject it with 401 unless the target
    /// endpoint explicitly allows anonymous access.
    /// </para>
    /// <para>
    /// See <c>docs/JWT_AUTHENTICATION.md</c> for the full architecture, token lifetime caveats,
    /// and 401 troubleshooting guidance.
    /// </para>
    /// </summary>
    public class BearerTokenPropagationHandler : DelegatingHandler
    {
        private readonly IAccessTokenAccessor _accessTokenAccessor;

        public BearerTokenPropagationHandler(IAccessTokenAccessor accessTokenAccessor)
        {
            _accessTokenAccessor = accessTokenAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = _accessTokenAccessor.Current;
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
