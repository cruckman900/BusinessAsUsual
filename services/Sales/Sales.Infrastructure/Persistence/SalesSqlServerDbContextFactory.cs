using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sales.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) Sales context. Used to scaffold
/// migrations under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class SalesSqlServerDbContextFactory : IDesignTimeDbContextFactory<SalesSqlServerDbContext>
{
    public SalesSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("SALES_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_Sales;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<SalesSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new SalesSqlServerDbContext(optionsBuilder.Options);
    }
}
