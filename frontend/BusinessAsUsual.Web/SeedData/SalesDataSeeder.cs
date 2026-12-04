using Microsoft.EntityFrameworkCore;

namespace BusinessAsUsual.Web.SeedData
{
    /// <summary>
    /// Seeds sample Sales data (quotes and orders) in development. Extracted from
    /// <see cref="Program"/> to keep the composition root free of bulk demo data.
    /// </summary>
    internal static class SalesDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<Sales.Infrastructure.Persistence.SalesDbContext>();

            if (await dbContext.Quotes.AnyAsync() || await dbContext.Orders.AnyAsync())
            {
                return; // Skip seeding if data exists
            }

            var demoCompanyId = BusinessAsUsual.Infrastructure.SeedData.DemoTenant.CompanyId;
            var now = DateTime.UtcNow;

            var quote = new Sales.Domain.Entities.Quote
            {
                Id = Guid.NewGuid().ToString(),
                CompanyId = demoCompanyId,
                QuoteNumber = "Q-1001",
                CustomerId = "CUST-001",
                CustomerName = "Contoso Ltd",
                CustomerEmail = "purchasing@contoso.com",
                Status = Sales.Domain.Enums.QuoteStatus.Sent,
                CreatedDate = now,
                SentDate = now,
                ExpiryDate = now.AddDays(30),
                LineItems = new List<Sales.Domain.Entities.QuoteLineItem>
                {
                    new() { Id = Guid.NewGuid().ToString(), ProductName = "Enterprise CRM Platform - Annual License", Quantity = 1, UnitPrice = 25000m }
                }
            };
            dbContext.Quotes.Add(quote);

            var order = new Sales.Domain.Entities.Order
            {
                Id = Guid.NewGuid().ToString(),
                CompanyId = demoCompanyId,
                OrderNumber = "SO-2001",
                CustomerId = "CUST-002",
                CustomerName = "Fabrikam Inc",
                CustomerEmail = "orders@fabrikam.com",
                Status = Sales.Domain.Enums.OrderStatus.Confirmed,
                OrderDate = now,
                ConfirmedDate = now,
                LineItems = new List<Sales.Domain.Entities.OrderLineItem>
                {
                    new() { Id = Guid.NewGuid().ToString(), ProductName = "Point of Sale Terminal", Quantity = 5, UnitPrice = 1200m }
                }
            };
            dbContext.Orders.Add(order);

            await dbContext.SaveChangesAsync();
            Console.WriteLine("✓ Seeded Sales data: 1 quote, 1 order");
        }
    }
}
