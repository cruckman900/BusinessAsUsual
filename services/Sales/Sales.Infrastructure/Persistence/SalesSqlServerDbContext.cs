using Microsoft.EntityFrameworkCore;

namespace Sales.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed Sales context used for real/production data. Migrations live under
/// <c>Migrations/SqlServer</c>.
/// </summary>
public class SalesSqlServerDbContext : SalesDbContext
{
    public SalesSqlServerDbContext(DbContextOptions<SalesSqlServerDbContext> options) : base(options)
    {
    }
}
