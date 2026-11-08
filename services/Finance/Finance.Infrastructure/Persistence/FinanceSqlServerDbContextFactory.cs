using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Finance.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) Finance context. Used by
/// <c>dotnet ef migrations add ... --context FinanceSqlServerDbContext</c> to scaffold migrations
/// under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class FinanceSqlServerDbContextFactory : IDesignTimeDbContextFactory<FinanceSqlServerDbContext>
{
    public FinanceSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("FINANCE_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_Finance;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<FinanceSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new FinanceSqlServerDbContext(optionsBuilder.Options);
    }
}
