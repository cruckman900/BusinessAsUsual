using Microsoft.EntityFrameworkCore;

namespace HR.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed HR context used for demo/persistent-demo data. Migrations for this
/// context live under <c>Migrations/Sqlite</c> and are applied via <c>Database.Migrate()</c>
/// at startup when the demo database mode is active.
/// </summary>
public class HRSqliteDbContext : HRDbContext
{
    public HRSqliteDbContext(DbContextOptions<HRSqliteDbContext> options) : base(options)
    {
    }
}
