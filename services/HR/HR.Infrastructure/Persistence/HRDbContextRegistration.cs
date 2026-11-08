using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;
namespace HR.Infrastructure.Persistence;

/// <summary>
/// Registers the HR DbContext against either the SQLite demo provider or the SQL Server
/// production provider, based on the "UseDemoDatabase" configuration flag (defaults to
/// true for local/demo runs). Both provider-specific contexts derive from the shared
/// <see cref="HRDbContext"/> base type, so repositories and consumers depend only on that
/// base type and are unaffected by which provider is active.
/// </summary>
public static class HRDbContextRegistration
{
    public static IServiceCollection AddHRDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("HRDatabase")
                ?? AppDataPathProvider.GetSqliteConnectionString("hr.db");

            services.AddDbContext<HRSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<HRDbContext>(sp => sp.GetRequiredService<HRSqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("HRDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_HR;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<HRSqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<HRDbContext>(sp => sp.GetRequiredService<HRSqlServerDbContext>());
        }

        return services;
    }

    /// <summary>
    /// Applies pending migrations for whichever HR provider is currently registered.
    /// </summary>
    public static async Task MigrateHRDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<HRDbContext>();
        await context.Database.MigrateAsync();
    }
}
