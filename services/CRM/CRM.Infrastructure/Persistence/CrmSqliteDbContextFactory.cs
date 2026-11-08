using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) CRM context. Used by
/// <c>dotnet ef migrations add ... --context CrmSqliteDbContext</c> to scaffold migrations
/// under <c>Migrations/Sqlite</c>. Not used at application runtime.
/// </summary>
public class CrmSqliteDbContextFactory : IDesignTimeDbContextFactory<CrmSqliteDbContext>
{
    public CrmSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CrmSqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=crm_designtime.db");

        return new CrmSqliteDbContext(optionsBuilder.Options);
    }
}
