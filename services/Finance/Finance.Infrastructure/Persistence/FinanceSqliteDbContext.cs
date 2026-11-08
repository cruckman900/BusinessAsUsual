using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed Finance context for demo persistence.
/// </summary>
public class FinanceSqliteDbContext : FinanceDbContext
{
    public FinanceSqliteDbContext(DbContextOptions<FinanceSqliteDbContext> options) : base(options)
    {
    }
}
