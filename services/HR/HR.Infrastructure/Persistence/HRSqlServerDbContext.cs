using Microsoft.EntityFrameworkCore;

namespace HR.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed HR context used for real/production data. Migrations for this
/// context live under <c>Migrations/SqlServer</c> and are applied via
/// <c>Database.Migrate()</c> at startup when running against production SQL Server.
/// </summary>
public class HRSqlServerDbContext : HRDbContext
{
    public HRSqlServerDbContext(DbContextOptions<HRSqlServerDbContext> options) : base(options)
    {
    }
}
