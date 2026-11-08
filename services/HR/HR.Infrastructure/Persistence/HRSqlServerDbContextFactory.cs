using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HR.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) HR context. Used by
/// <c>dotnet ef migrations add ... --context HRSqlServerDbContext</c> to scaffold migrations
/// under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class HRSqlServerDbContextFactory : IDesignTimeDbContextFactory<HRSqlServerDbContext>
{
    public HRSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("HR_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_HR;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<HRSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new HRSqlServerDbContext(optionsBuilder.Options);
    }
}
