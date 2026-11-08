using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed Inventory context used for real/production data. Migrations live
/// under <c>Migrations/SqlServer</c>.
/// </summary>
public class InventorySqlServerDbContext : InventoryDbContext
{
    public InventorySqlServerDbContext(DbContextOptions<InventorySqlServerDbContext> options) : base(options)
    {
    }
}
