using Microsoft.EntityFrameworkCore;

namespace Mining.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed Mining context used for demo/persistent-demo data.
/// </summary>
public class MiningSqliteDbContext : MiningDbContext
{
    public MiningSqliteDbContext(DbContextOptions<MiningSqliteDbContext> options) : base(options)
    {
    }
}
