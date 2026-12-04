using BusinessAsUsual.Application.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HR.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) HR context. Used by
/// <c>dotnet ef migrations add ... --context HRSqliteDbContext</c> and
/// <c>dotnet ef database update ... --context HRSqliteDbContext</c> to scaffold/apply
/// migrations under <c>Migrations/Sqlite</c>. Points at the same App_Data/hr.db file the
/// running HR.API uses (see <see cref="HRDbContextRegistration"/>), so that
/// "dotnet ef database update" actually updates the database the app reads from instead of
/// a throwaway file in the current working directory.
/// </summary>
public class HRSqliteDbContextFactory : IDesignTimeDbContextFactory<HRSqliteDbContext>
{
    public HRSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HRSqliteDbContext>();
        optionsBuilder.UseSqlite(AppDataPathProvider.GetSqliteConnectionString("hr.db"));

        return new HRSqliteDbContext(optionsBuilder.Options);
    }
}
