using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HR.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) HR context. Used by
/// <c>dotnet ef migrations add ... --context HRSqliteDbContext</c> to scaffold migrations
/// under <c>Migrations/Sqlite</c>. Not used at application runtime.
/// </summary>
public class HRSqliteDbContextFactory : IDesignTimeDbContextFactory<HRSqliteDbContext>
{
    public HRSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HRSqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=hr_designtime.db");

        return new HRSqliteDbContext(optionsBuilder.Options);
    }
}
