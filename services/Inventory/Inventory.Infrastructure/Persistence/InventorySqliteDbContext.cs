using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed Inventory context used for demo/persistent-demo data. Migrations live
/// under <c>Migrations/Sqlite</c>.
/// </summary>
public class InventorySqliteDbContext : InventoryDbContext
{
    public InventorySqliteDbContext(DbContextOptions<InventorySqliteDbContext> options) : base(options)
    {
    }
}
