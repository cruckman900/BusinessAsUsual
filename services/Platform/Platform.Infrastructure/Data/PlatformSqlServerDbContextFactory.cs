using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Platform.Infrastructure.Data;

/// <summary>
/// Design-time factory for the SQL Server (production) Platform context. Used to scaffold
/// migrations under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class PlatformSqlServerDbContextFactory : IDesignTimeDbContextFactory<PlatformSqlServerDbContext>
{
    public PlatformSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("PLATFORM_SQL_CONNECTION_STRING")
            ?? "Server=(localdb)\\mssqllocaldb;Database=BusinessAsUsual_Platform;Trusted_Connection=True;MultipleActiveResultSets=true";

        var optionsBuilder = new DbContextOptionsBuilder<PlatformSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new PlatformSqlServerDbContext(optionsBuilder.Options);
    }
}
