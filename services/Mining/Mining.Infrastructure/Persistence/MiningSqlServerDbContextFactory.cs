using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mining.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) Mining context. Used by
/// <c>dotnet ef migrations add ... --context MiningSqlServerDbContext</c> to scaffold migrations
/// under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class MiningSqlServerDbContextFactory : IDesignTimeDbContextFactory<MiningSqlServerDbContext>
{
    public MiningSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MINING_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_Mining;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<MiningSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new MiningSqlServerDbContext(optionsBuilder.Options);
    }
}
