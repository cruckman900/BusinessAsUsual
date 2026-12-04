using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Inventory.Infrastructure.Persistence;
using Microsoft.AspNetCore.TestHost;

namespace Inventory.IntegrationTests;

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
        // Inventory.API/Program.cs points its SQLite demo provider at a shared file under the
        // solution-wide App_Data folder. Every WebApplicationFactory instance (one per test
        // class, run in parallel by xUnit) runs its own Migrate()+Seed() against that same
        // physical file, causing concurrent writers to corrupt the file or double-insert
        // identical seed rows (UNIQUE constraint violations). Give each factory instance its
        // own isolated SQLite file so test classes never share database state or concurrency.
        var testFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<InventorySqliteDbContext>));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                var dbPath = Path.Combine(Path.GetTempPath(), $"inventory-tests-{Guid.NewGuid():N}.db");
                services.AddDbContext<InventorySqliteDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));

                // Inventory.API's ModuleRegistrationHostedService runs a background retry/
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
        client.DefaultRequestHeaders.Add("X-Company-Id", TestCompanyId);
        client.DefaultRequestHeaders.Add("X-Tenant-Db", TestTenantDb);
        client.DefaultRequestHeaders.Add("X-User-Id", TestUserId);
        return client;
    }
}

