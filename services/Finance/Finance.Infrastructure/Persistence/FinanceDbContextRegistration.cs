using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Persistence;

/// <summary>
/// Registers the Finance DbContext against either the SQLite demo provider or the SQL Server
/// production provider, based on the "UseDemoDatabase" configuration flag (defaults to
/// true for local/demo runs). Both provider-specific contexts derive from the shared
/// <see cref="FinanceDbContext"/> base type, so repositories and consumers depend only on that
/// base type and are unaffected by which provider is active.
/// </summary>
public static class FinanceDbContextRegistration
{
    public static IServiceCollection AddFinanceDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("FinanceDatabase")
                ?? AppDataPathProvider.GetSqliteConnectionString("finance.db");

            services.AddDbContext<FinanceSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<FinanceDbContext>(sp => sp.GetRequiredService<FinanceSqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("FinanceDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_Finance;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<FinanceSqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<FinanceDbContext>(sp => sp.GetRequiredService<FinanceSqlServerDbContext>());
        }

        return services;
    }

    /// <summary>
    /// Applies pending migrations for whichever Finance provider is currently registered.
    /// </summary>
    public static async Task MigrateFinanceDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
        await context.Database.MigrateAsync();
    }
}
