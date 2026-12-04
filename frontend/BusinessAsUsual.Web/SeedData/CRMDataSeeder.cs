namespace BusinessAsUsual.Web.SeedData
{
    /// <summary>
    /// Seeds sample CRM data (leads, customers, opportunities, activities, email templates) in
    /// development. Reuses CRM.Infrastructure.Persistence.CrmSeeder so the shell and CRM.API
    /// stay in sync. Extracted from <see cref="Program"/> to keep the composition root free of
    /// bulk demo data.
    /// </summary>
    internal static class CRMDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CRM.Infrastructure.Persistence.CrmDbContext>();
            await new CRM.Infrastructure.Persistence.CrmSeeder(dbContext).SeedAsync();
        }
    }
}
