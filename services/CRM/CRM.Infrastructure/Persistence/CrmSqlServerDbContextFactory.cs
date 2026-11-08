using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CRM.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) CRM context. Used by
/// <c>dotnet ef migrations add ... --context CrmSqlServerDbContext</c> to scaffold migrations
/// under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class CrmSqlServerDbContextFactory : IDesignTimeDbContextFactory<CrmSqlServerDbContext>
{
    public CrmSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("CRM_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_CRM;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<CrmSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new CrmSqlServerDbContext(optionsBuilder.Options);
    }
}
