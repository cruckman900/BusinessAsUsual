using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Platform.Infrastructure.Data;

/// <summary>
/// Design-time factory for the SQLite (demo) Platform context. Used to scaffold migrations
/// under <c>Migrations/Sqlite</c>. Not used at application runtime.
/// </summary>
public class PlatformSqliteDbContextFactory : IDesignTimeDbContextFactory<PlatformSqliteDbContext>
{
    public PlatformSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PlatformSqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=platform_designtime.db");

        return new PlatformSqliteDbContext(optionsBuilder.Options);
    }
}
