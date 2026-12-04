namespace BusinessAsUsual.Web.SeedData
{
    /// <summary>
    /// Seeds sample Mining data (extraction sites, equipment, material extractions, safety
    /// incidents) in development via the shared MiningSeeder. Extracted from
    /// <see cref="Program"/> to keep the composition root free of bulk demo data.
    /// </summary>
    internal static class MiningDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<Mining.Infrastructure.Persistence.MiningDbContext>();
            await new Mining.API.Seeding.MiningSeeder(dbContext).SeedAsync();
        }
    }
}
