using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BusinessAsUsual.Infrastructure.Testing
{
    /// <summary>
    /// Authentication handler for functional/integration tests. Bypasses real JWT
    /// validation and always authenticates the caller with a fake principal, so
    /// WebApplicationFactory-based tests can exercise [Authorize]-protected endpoints
    /// without issuing/validating a real token.
    /// </summary>
    /// <remarks>
    /// Register with:
    /// <code>
    /// services.AddAuthentication(TestAuthHandler.SchemeName)
    ///     .AddScheme&lt;AuthenticationSchemeOptions, TestAuthHandler&gt;(TestAuthHandler.SchemeName, _ => { });
    /// </code>
    /// and set it as the default scheme so [Authorize]/fallback policies are satisfied.
    /// The test caller's CompanyId/UserId claims default to fixed test GUIDs and can be
    /// customized per-request via the "X-Test-CompanyId"/"X-Test-UserId" request headers.
    /// </remarks>
    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Test";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var companyId = Request.Headers["X-Test-CompanyId"].FirstOrDefault()
                ?? "11111111-1111-1111-1111-111111111111";
            var userId = Request.Headers["X-Test-UserId"].FirstOrDefault()
                ?? "22222222-2222-2222-2222-222222222222";
            var tenantDb = Request.Headers["X-Test-TenantDb"].FirstOrDefault();

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId),
                new(ClaimTypes.Name, "test-user"),
                new(ClaimTypes.Email, "test-user@example.com"),
                new("company_id", companyId),
                new("CompanyId", companyId)
            };

            if (!string.IsNullOrEmpty(tenantDb))
            {
                claims.Add(new Claim("TenantDb", tenantDb));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
