namespace BusinessAsUsual.Web.SeedData
{
    /// <summary>
    /// Seeds the LMS database with demo courses and content. Extracted from
    /// <see cref="Program"/> to keep the composition root free of bulk demo data.
    /// </summary>
    internal static class LMSDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LMS.Infrastructure.Persistence.LMSDbContext>();
            var seedData = scope.ServiceProvider.GetRequiredService<LMS.Infrastructure.Data.LMSSeedData>();

            try
            {
                // Seed the data (database already initialized by DatabaseMigration.InitializeLMSDatabaseAsync)
                await seedData.SeedAsync();
                Console.WriteLine("✓ Seeded LMS data successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error seeding LMS data: {ex.Message}");
            }
        }
    }
}
