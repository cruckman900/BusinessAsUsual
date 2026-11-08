using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed CRM context for demo persistence.
/// </summary>
public class CrmSqliteDbContext : CrmDbContext
{
    public CrmSqliteDbContext(DbContextOptions<CrmSqliteDbContext> options) : base(options)
    {
    }
}
