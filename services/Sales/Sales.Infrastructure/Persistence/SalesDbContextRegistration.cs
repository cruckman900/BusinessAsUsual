using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;

namespace Sales.Infrastructure.Persistence;

/// <summary>
/// Registers the Sales DbContext against either the SQLite demo provider or the SQL Server
/// production provider, based on the "UseDemoDatabase" configuration flag (defaults to true
/// for local/demo runs). Both provider-specific contexts derive from the shared
/// <see cref="SalesDbContext"/> base type, so repositories depend only on that base type.
/// </summary>
public static class SalesDbContextRegistration
{
    public static IServiceCollection AddSalesDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("SalesDatabase")
                ?? AppDataPathProvider.GetSqliteConnectionString("sales.db");

            services.AddDbContext<SalesSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<SalesDbContext>(sp => sp.GetRequiredService<SalesSqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("SalesDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_Sales;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<SalesSqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<SalesDbContext>(sp => sp.GetRequiredService<SalesSqlServerDbContext>());
        }

        return services;
    }
}
