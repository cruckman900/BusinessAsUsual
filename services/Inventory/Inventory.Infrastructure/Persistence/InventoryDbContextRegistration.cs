using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// Registers the Inventory DbContext against either the SQLite demo provider or the SQL
/// Server production provider, based on the "UseDemoDatabase" configuration flag (defaults
/// to true for local/demo runs). Both provider-specific contexts derive from the shared
/// <see cref="InventoryDbContext"/> base type, so repositories depend only on that base type.
/// </summary>
public static class InventoryDbContextRegistration
{
    public static IServiceCollection AddInventoryDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("InventoryDatabase")
                ?? AppDataPathProvider.GetSqliteConnectionString("inventory.db");

            services.AddDbContext<InventorySqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<InventoryDbContext>(sp => sp.GetRequiredService<InventorySqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("InventoryDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_Inventory;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<InventorySqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<InventoryDbContext>(sp => sp.GetRequiredService<InventorySqlServerDbContext>());
        }

        return services;
    }
}
