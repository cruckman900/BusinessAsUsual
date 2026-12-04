using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed LMS context used for real/production data. Migrations live
/// under <c>Migrations/SqlServer</c>.
/// </summary>
public class LMSSqlServerDbContext : LMSDbContext
{
    public LMSSqlServerDbContext(DbContextOptions<LMSSqlServerDbContext> options) : base(options)
    {
    }
}
