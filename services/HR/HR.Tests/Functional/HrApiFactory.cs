using BusinessAsUsual.Infrastructure.Testing;
using HR.Application.Services;
using HR.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HR.Tests.Functional;

/// <summary>
/// Boots the HR API in-process for functional tests. Forces the EF Core in-memory
/// provider and stubs out Module Registry registration so no external services are required.
/// </summary>
public class HrApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Use Production and force the in-memory provider so startup takes the
        // EnsureCreated() path instead of applying SQL Server migrations.
        builder.UseEnvironment("Production");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseInMemoryDatabase"] = "true"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Program.cs registers the DbContext with SQLite/SQL Server based on config read
            // before this runs, so strip every EF Core registration and re-add the in-memory
            // provider via a concrete HRDbContext subclass. In EF Core 9 the provider is applied
            // via IDbContextOptionsConfiguration<T>, which must also be removed or multiple
            // providers end up registered.
            RemoveAll(services, typeof(DbContextOptions<HRSqliteDbContext>));
            RemoveAll(services, typeof(DbContextOptions<HRSqlServerDbContext>));
            RemoveAll(services, typeof(DbContextOptions));
            RemoveAll(services, typeof(IDbContextOptionsConfiguration<HRSqliteDbContext>));
            RemoveAll(services, typeof(IDbContextOptionsConfiguration<HRSqlServerDbContext>));
            RemoveAll(services, typeof(HRSqliteDbContext));
            RemoveAll(services, typeof(HRSqlServerDbContext));
            RemoveAll(services, typeof(HRDbContext));

            services.AddDbContext<HRSqliteDbContext>(options =>
                options.UseInMemoryDatabase("HR-Tests"));
            services.AddScoped<HRDbContext>(sp => sp.GetRequiredService<HRSqliteDbContext>());

            // Replace the real registration service with a no-op stub.
            RemoveAll(services, typeof(IModuleRegistrationService));
            services.AddScoped<IModuleRegistrationService, NoOpModuleRegistrationService>();

            // Replace real JWT bearer authentication with a fake scheme that always
            // authenticates the caller, so [Authorize]-protected endpoints (enforced by
            // the shared fallback authorization policy) work without issuing real tokens.
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }

    private static void RemoveAll(IServiceCollection services, Type serviceType)
    {
        var descriptors = services.Where(d => d.ServiceType == serviceType).ToList();
        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }
    }

    private sealed class NoOpModuleRegistrationService : IModuleRegistrationService
    {
        public Task RegisterWithModuleRegistryAsync() => Task.CompletedTask;
    }
}
