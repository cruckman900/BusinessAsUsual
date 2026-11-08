using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sales.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) Sales context. Used to scaffold migrations
/// under <c>Migrations/Sqlite</c>. Not used at application runtime.
/// </summary>
public class SalesSqliteDbContextFactory : IDesignTimeDbContextFactory<SalesSqliteDbContext>
{
    public SalesSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SalesSqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=sales_designtime.db");

        return new SalesSqliteDbContext(optionsBuilder.Options);
    }
}
