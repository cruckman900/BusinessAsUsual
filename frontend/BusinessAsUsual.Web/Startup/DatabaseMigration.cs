using Microsoft.EntityFrameworkCore;

namespace BusinessAsUsual.Web.Startup
{
    /// <summary>
    /// EF Core migration/initialization helpers for the per-module SQLite databases used by the
    /// shell. Extracted from <see cref="Program"/> to keep the composition root focused on
    /// top-level wiring.
    /// </summary>
    internal static class DatabaseMigration
    {
        /// <summary>
        /// Applies pending EF Core migrations for a module's SQLite DbContext, tolerating
        /// missing/unavailable databases gracefully so shell startup is not blocked.
        /// </summary>
        public static async Task MigrateModuleDatabaseAsync<TContext>(IServiceProvider services, string moduleName)
            where TContext : Microsoft.EntityFrameworkCore.DbContext
        {
            try
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<TContext>();

                if (context.Database.IsRelational())
                {
                    Console.WriteLine($"Applying {moduleName} database migrations...");
                    await context.Database.MigrateAsync();
                    Console.WriteLine($"✓ {moduleName} database migrations applied");
                }
                else
                {
                    await context.Database.EnsureCreatedAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Warning: {moduleName} database initialization failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Initialize LMS database (run migrations) in all environments
        /// </summary>
        public static async Task InitializeLMSDatabaseAsync(IServiceProvider services)
        {
            try
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LMS.Infrastructure.Persistence.LMSDbContext>();

                if (context.Database.IsRelational())
                {
                    Console.WriteLine("Applying LMS database migrations...");
                    await context.Database.MigrateAsync();
                    Console.WriteLine("✓ LMS database migrations applied");
                }
                else
                {
                    Console.WriteLine("✓ In-memory database ready for LMS");
                    await context.Database.EnsureCreatedAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Warning: LMS database initialization failed: {ex.Message}");
            }
        }
    }
}
