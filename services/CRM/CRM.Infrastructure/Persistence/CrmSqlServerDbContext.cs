using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// SQL Server-backed CRM context for realtime/production data.
/// </summary>
public class CrmSqlServerDbContext : CrmDbContext
{
    public CrmSqlServerDbContext(DbContextOptions<CrmSqlServerDbContext> options) : base(options)
    {
    }
}
