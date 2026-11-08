using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) Inventory context. Used to scaffold
/// migrations under <c>Migrations/Sqlite</c>. Not used at application runtime.
/// </summary>
public class InventorySqliteDbContextFactory : IDesignTimeDbContextFactory<InventorySqliteDbContext>
{
    public InventorySqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InventorySqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=inventory_designtime.db");

        return new InventorySqliteDbContext(optionsBuilder.Options);
    }
}
