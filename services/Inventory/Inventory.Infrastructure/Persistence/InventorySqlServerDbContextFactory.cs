using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) Inventory context. Used to
/// scaffold migrations under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class InventorySqlServerDbContextFactory : IDesignTimeDbContextFactory<InventorySqlServerDbContext>
{
    public InventorySqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("INVENTORY_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_Inventory;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<InventorySqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new InventorySqlServerDbContext(optionsBuilder.Options);
    }
}
