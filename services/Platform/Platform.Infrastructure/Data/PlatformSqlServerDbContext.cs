using Microsoft.EntityFrameworkCore;

namespace Platform.Infrastructure.Data;

/// <summary>
/// SQL Server-backed Platform context used for real/production data. Migrations live under
/// <c>Migrations/SqlServer</c>.
/// </summary>
public class PlatformSqlServerDbContext : PlatformDbContext
{
    public PlatformSqlServerDbContext(DbContextOptions<PlatformSqlServerDbContext> options) : base(options)
    {
    }
}
