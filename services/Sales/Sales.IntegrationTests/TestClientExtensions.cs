using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Sales.Infrastructure.Persistence;

namespace Sales.IntegrationTests;

/// <summary>
/// Delegating handler that immediately fails every request without attempting a real
/// network connection. Used to replace the "InventoryApi"/"CrmApi" named HttpClients in
/// tests: Sales.API's startup-time SalesSeeder calls these synchronously via
/// IHttpClientFactory to fetch cross-module demo data, and the real base addresses
/// (http://localhost:5142 / :5004) have nothing listening on them in CI, so letting the
/// real HttpClientHandler attempt a TCP connect can add substantial delay (compounded
/// across every WebApplicationFactory instance/test class) before SalesSeeder's try/catch
/// falls back to hardcoded data. SalesSeeder already handles failures gracefully, so
/// failing fast here is safe and preserves the intended fallback behavior.
/// </summary>
internal sealed class ImmediateFailureHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => throw new HttpRequestException("Simulated unreachable host for integration tests.");
}

/// <summary>
/// Helper for creating <see cref="HttpClient"/> instances in integration tests that
/// automatically satisfy BusinessAsUsual.Infrastructure.Middleware.TenantResolutionMiddleware,
/// which requires tenant context (X-Company-Id / X-Tenant-Db headers, or equivalent JWT claims)
/// on every request that is not explicitly marked with AllowAnonymousTenantAttribute.
/// </summary>
internal static class TestClientExtensions
{
    public const string TestCompanyId = "11111111-1111-1111-1111-111111111111";
    public const string TestTenantDb = "TestTenantDb";
    public const string TestUserId = "22222222-2222-2222-2222-222222222222";

    public static HttpClient CreateTenantClient<TEntryPoint>(this WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class
    {
        // Sales.API/Program.cs points its SQLite demo provider at a shared file under the
        // solution-wide App_Data folder. Every WebApplicationFactory instance (one per test
        // class, run in parallel by xUnit) runs its own Migrate()+Seed() against that same
        // physical file, causing concurrent writers to corrupt the file (SQLite errors
        // surfacing as ArgumentOutOfRangeException from sqlite3_prepare_v2) or double-insert
        // identical seed rows (UNIQUE constraint violations). Give each factory instance its
        // own isolated SQLite file so test classes never share database state or concurrency.
        var testFactory = factory.WithWebHostBuilder(builder =>
        {
            // Sales.API/appsettings.json sets EventBus:Provider=Broker, which registers a
            // real MassTransit/RabbitMQ bus (AddMassTransit + UsingRabbitMq) pointed at
            // localhost:5672. Nothing listens there in CI/tests. Force the in-process event
            // bus instead so the test host never attempts to start/connect a RabbitMQ bus
            // connection, which could otherwise block host startup or process shutdown.
            builder.UseSetting("EventBus:Provider", "InProcess");

            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<SalesSqliteDbContext>));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                var dbPath = Path.Combine(Path.GetTempPath(), $"sales-tests-{Guid.NewGuid():N}.db");
                services.AddDbContext<SalesSqliteDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));

                // Sales.API's ModuleRegistrationHostedService blocks in StartAsync() while it
                // POSTs to an (in CI, unreachable) module registry at http://localhost:5100.
                // Since IHostedService.StartAsync must complete before the test server is
                // considered started, this blocks every WebApplicationFactory instance for up
                // to the HttpClient's default 100s timeout. Remove it entirely for tests.
                var hostedServiceDescriptors = services
                    .Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)
                        && d.ImplementationType?.Name == "ModuleRegistrationHostedService")
                    .ToList();
                foreach (var hostedServiceDescriptor in hostedServiceDescriptors)
                {
                    services.Remove(hostedServiceDescriptor);
                }

                // SalesSeeder (invoked synchronously during app startup, before this test
                // server finishes starting) calls out over HTTP to the "InventoryApi" and
                // "CrmApi" named clients to fetch cross-module demo data. Nothing listens on
                // their real base addresses in tests/CI, so replace the primary handler for
                // both with one that fails instantly instead of attempting a real (and
                // potentially slow-to-fail) TCP connection. SalesSeeder already falls back to
                // hardcoded data on failure, so this preserves existing seeding behavior.
                services.AddHttpClient("InventoryApi")
                    .ConfigurePrimaryHttpMessageHandler(() => new ImmediateFailureHandler());
                services.AddHttpClient("CrmApi")
                    .ConfigurePrimaryHttpMessageHandler(() => new ImmediateFailureHandler());
            });
        });

        var client = testFactory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", TestCompanyId);
        client.DefaultRequestHeaders.Add("X-Tenant-Db", TestTenantDb);
        client.DefaultRequestHeaders.Add("X-User-Id", TestUserId);
        return client;
    }
}

