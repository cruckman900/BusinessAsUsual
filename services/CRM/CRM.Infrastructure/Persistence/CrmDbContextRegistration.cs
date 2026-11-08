using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// Registers the CRM DbContext against either the SQLite demo provider or the SQL Server
/// production provider, based on the "UseDemoDatabase" configuration flag (defaults to
/// true for local/demo runs). Both provider-specific contexts derive from the shared
/// <see cref="CrmDbContext"/> base type, so repositories and consumers depend only on that
/// base type and are unaffected by which provider is active.
/// </summary>
public static class CrmDbContextRegistration
{
    public static IServiceCollection AddCrmDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("CrmDatabase")
                ?? AppDataPathProvider.GetSqliteConnectionString("crm.db");

            services.AddDbContext<CrmSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<CrmDbContext>(sp => sp.GetRequiredService<CrmSqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("CrmDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_CRM;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<CrmSqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<CrmDbContext>(sp => sp.GetRequiredService<CrmSqlServerDbContext>());
        }

        return services;
    }

    /// <summary>
    /// Applies pending migrations for whichever CRM provider is currently registered.
    /// </summary>
    public static async Task MigrateCrmDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        await context.Database.MigrateAsync();
    }
}
