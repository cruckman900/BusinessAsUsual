using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LMS.Infrastructure.Persistence;

public class LMSSqliteDbContextFactory : IDesignTimeDbContextFactory<LMSSqliteDbContext>
{
    public LMSSqliteDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<LMSSqliteDbContext>();

        // Use SQLite for design-time operations
        optionsBuilder.UseSqlite("Data Source=lms_designtime.db");

        return new LMSSqliteDbContext(optionsBuilder.Options);
    }
}
