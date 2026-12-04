using Microsoft.EntityFrameworkCore;

namespace BusinessAsUsual.Web.SeedData
{
    /// <summary>
    /// Seeds sample Services (catalog) data in development. Extracted from
    /// <see cref="Program"/> to keep the composition root free of bulk demo data.
    /// </summary>
    internal static class ServicesDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<global::Services.Infrastructure.Data.ServicesDbContext>();

            if (await dbContext.Services.AnyAsync())
            {
                return; // Skip seeding if data exists
            }

            var demoCompanyId = BusinessAsUsual.Infrastructure.SeedData.DemoTenant.CompanyId;
            var now = DateTime.UtcNow;

            var seedServices = new List<global::Services.Domain.Entities.Service>
            {
                new() { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Standard Consultation", Description = "A standard 30-minute consultation.", BasePrice = 49.99M, IsActive = true, CreatedAt = now },
                new() { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Premium Consultation", Description = "A 60-minute deep-dive session.", BasePrice = 99.99M, IsActive = true, CreatedAt = now },
                new() { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "On-site Visit", Description = "Travel to customer site for assessment.", BasePrice = 199.99M, IsActive = true, CreatedAt = now }
            };

            dbContext.Services.AddRange(seedServices);
            await dbContext.SaveChangesAsync();
            Console.WriteLine("✓ Seeded Services data: 3 catalog services");
        }
    }
}
