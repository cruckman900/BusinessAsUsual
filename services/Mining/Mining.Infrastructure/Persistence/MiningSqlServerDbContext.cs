using Microsoft.EntityFrameworkCore;

namespace Mining.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed Mining context used for production data.
/// </summary>
public class MiningSqlServerDbContext : MiningDbContext
{
    public MiningSqlServerDbContext(DbContextOptions<MiningSqlServerDbContext> options) : base(options)
    {
    }
}
