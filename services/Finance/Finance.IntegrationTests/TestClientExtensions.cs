using BusinessAsUsual.Infrastructure.Testing;
using Finance.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Finance.IntegrationTests;

/// <summary>
/// Helper for creating <see cref="HttpClient"/> instances in integration tests that
/// automatically satisfy BusinessAsUsual.Infrastructure.Middleware.TenantResolutionMiddleware
/// AND the real JWT bearer authentication configured for Finance.API (the only API in this
/// solution that calls AddSharedJwtAuthentication with a RequireAuthenticatedUser fallback
/// policy). Without a valid bearer token, UseAuthorization() rejects every request with 401
/// before TenantResolutionMiddleware's own tenant-header check even runs, so for Finance we
/// must swap in TestAuthHandler as the default authentication scheme for the test host and
/// send its expected X-Test-* headers (which it turns into CompanyId/TenantDb claims that
/// TenantResolutionMiddleware reads).
/// </summary>
internal static class TestClientExtensions
{
    public const string TestCompanyId = "11111111-1111-1111-1111-111111111111";
    public const string TestTenantDb = "TestTenantDb";
    public const string TestUserId = "22222222-2222-2222-2222-222222222222";

    public static HttpClient CreateTenantClient<TEntryPoint>(this WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class
    {
        var testFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

                // Force the "Test" scheme to be used for authenticate/challenge, overriding the
                // real JWT bearer scheme registered by Finance.API's Program.cs so [Authorize]/
                // the RequireAuthenticatedUser fallback policy are satisfied by TestAuthHandler.
                services.PostConfigure<Microsoft.AspNetCore.Authentication.AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                });

                // Finance.API/Program.cs points its SQLite demo provider at a shared file under
                // the solution-wide App_Data folder. Every WebApplicationFactory instance (one
                // per test class, run in parallel by xUnit) runs its own Migrate()+Seed()
                // against that same physical file, causing concurrent writers to corrupt the
                // file or double-insert identical seed rows (UNIQUE constraint violations).
                // Give each factory instance its own isolated SQLite file so test classes never
                // share database state or concurrency.
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<FinanceSqliteDbContext>));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                var dbPath = Path.Combine(Path.GetTempPath(), $"finance-tests-{Guid.NewGuid():N}.db");
                services.AddDbContext<FinanceSqliteDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));

                // Finance.API's ModuleRegistrationHostedService runs a background retry/
                // heartbeat loop that repeatedly POSTs to an (in CI, unreachable) module
                // registry at http://localhost:5100. It doesn't block startup, but it keeps
                // retrying for the lifetime of the host and can delay clean shutdown across
                // many parallel WebApplicationFactory instances. Remove it entirely for tests.
                var hostedServiceDescriptors = services
                    .Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)
                        && d.ImplementationType?.Name == "ModuleRegistrationHostedService")
                    .ToList();
                foreach (var hostedServiceDescriptor in hostedServiceDescriptors)
                {
                    services.Remove(hostedServiceDescriptor);
                }
            });
        });

        var client = testFactory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-CompanyId", TestCompanyId);
        client.DefaultRequestHeaders.Add("X-Test-TenantDb", TestTenantDb);
        client.DefaultRequestHeaders.Add("X-Test-UserId", TestUserId);
        client.DefaultRequestHeaders.Add("X-Company-Id", TestCompanyId);
        client.DefaultRequestHeaders.Add("X-Tenant-Db", TestTenantDb);
        client.DefaultRequestHeaders.Add("X-User-Id", TestUserId);
        return client;
    }
}


