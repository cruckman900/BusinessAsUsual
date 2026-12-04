using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed LMS context used for demo/persistent-demo data. Migrations live
/// under <c>Migrations/Sqlite</c>.
/// </summary>
public class LMSSqliteDbContext : LMSDbContext
{
    public LMSSqliteDbContext(DbContextOptions<LMSSqliteDbContext> options) : base(options)
    {
    }
}
