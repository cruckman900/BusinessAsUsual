using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Finance.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) Finance context. Used by
/// <c>dotnet ef migrations add ... --context FinanceSqliteDbContext</c> to scaffold migrations
/// under <c>Migrations/Sqlite</c>. Not used at application runtime.
/// </summary>
public class FinanceSqliteDbContextFactory : IDesignTimeDbContextFactory<FinanceSqliteDbContext>
{
    public FinanceSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FinanceSqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=finance_designtime.db");

        return new FinanceSqliteDbContext(optionsBuilder.Options);
    }
}
