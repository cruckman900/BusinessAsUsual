using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed Finance context for realtime/production data.
/// </summary>
public class FinanceSqlServerDbContext : FinanceDbContext
{
    public FinanceSqlServerDbContext(DbContextOptions<FinanceSqlServerDbContext> options) : base(options)
    {
    }
}
