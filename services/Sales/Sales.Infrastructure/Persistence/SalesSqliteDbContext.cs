using Microsoft.EntityFrameworkCore;

namespace Sales.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed Sales context used for demo/persistent-demo data. Migrations live under
/// <c>Migrations/Sqlite</c>.
/// </summary>
public class SalesSqliteDbContext : SalesDbContext
{
    public SalesSqliteDbContext(DbContextOptions<SalesSqliteDbContext> options) : base(options)
    {
    }
}
