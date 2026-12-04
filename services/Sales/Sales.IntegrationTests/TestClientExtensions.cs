using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sales.Infrastructure.Persistence;

namespace Sales.IntegrationTests;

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
            builder.ConfigureTestServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<SalesSqliteDbContext>));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                var dbPath = Path.Combine(Path.GetTempPath(), $"sales-tests-{Guid.NewGuid():N}.db");
                services.AddDbContext<SalesSqliteDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));
            });
        });

        var client = testFactory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Company-Id", TestCompanyId);
        client.DefaultRequestHeaders.Add("X-Tenant-Db", TestTenantDb);
        client.DefaultRequestHeaders.Add("X-User-Id", TestUserId);
        return client;
    }
}

