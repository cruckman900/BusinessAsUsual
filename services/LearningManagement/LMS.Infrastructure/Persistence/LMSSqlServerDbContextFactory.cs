using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LMS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for the SQL Server (production) LMS context. Used to scaffold
/// migrations under <c>Migrations/SqlServer</c>. Not used at application runtime.
/// </summary>
public class LMSSqlServerDbContextFactory : IDesignTimeDbContextFactory<LMSSqlServerDbContext>
{
    public LMSSqlServerDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("LMS_SQL_CONNECTION_STRING")
            ?? "Server=localhost;Database=BusinessAsUsual_LMS;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<LMSSqlServerDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new LMSSqlServerDbContext(optionsBuilder.Options);
    }
}
