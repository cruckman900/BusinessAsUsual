using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mining.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQLite (demo) Mining context, used by
/// <c>dotnet ef migrations add ... --context MiningSqliteDbContext</c>.
/// </summary>
public class MiningSqliteDbContextFactory : IDesignTimeDbContextFactory<MiningSqliteDbContext>
{
    public MiningSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MiningSqliteDbContext>();
        optionsBuilder.UseSqlite("Data Source=mining_designtime.db");

        return new MiningSqliteDbContext(optionsBuilder.Options);
    }
}
