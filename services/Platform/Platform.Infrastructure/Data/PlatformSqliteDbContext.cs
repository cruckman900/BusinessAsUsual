using Microsoft.EntityFrameworkCore;

namespace Platform.Infrastructure.Data;

/// <summary>
/// SQLite-backed Platform context used for demo/persistent-demo data. Migrations live under
/// <c>Migrations/Sqlite</c>.
/// </summary>
public class PlatformSqliteDbContext : PlatformDbContext
{
    public PlatformSqliteDbContext(DbContextOptions<PlatformSqliteDbContext> options) : base(options)
    {
    }
}
