using Microsoft.EntityFrameworkCore;

namespace BusinessAsUsual.Web.SeedData
{
    /// <summary>
    /// Seeds sample Inventory data (warehouse, supplier, products, stock) in development.
    /// Extracted from <see cref="Program"/> to keep the composition root free of bulk demo data.
    /// </summary>
    internal static class InventoryDataSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<Inventory.Infrastructure.Persistence.InventoryDbContext>();

            if (await dbContext.Products.AnyAsync())
            {
                return; // Skip seeding if data exists
            }

            var demoCompanyId = BusinessAsUsual.Infrastructure.SeedData.DemoTenant.CompanyId;
            var now = DateTime.UtcNow;

            var warehouse = new Inventory.Domain.Entities.Warehouse
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                Name = "Main Warehouse",
                Code = "WH-001",
                Address = "123 Industrial Blvd",
                City = "Business City",
                State = "CA",
                ZipCode = "90210",
                Country = "USA",
                IsActive = true,
                CreatedAt = now
            };
            dbContext.Warehouses.Add(warehouse);

            var supplier = new Inventory.Domain.Entities.Supplier
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                Name = "Acme Corp",
                Code = "SUP-001",
                ContactName = "John Doe",
                Email = "john@acme.com",
                Phone = "555-1234",
                Address = "789 Supply St",
                City = "Supplier City",
                State = "CA",
                ZipCode = "90212",
                Country = "USA",
                IsActive = true,
                CreatedAt = now
            };
            dbContext.Suppliers.Add(supplier);

            var products = new[]
            {
                new Inventory.Domain.Entities.Product { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Enterprise CRM Platform - Annual License", SKU = "SW-CRM-001", Description = "Full-featured CRM platform with unlimited users", Category = "Software", Cost = 15000m, Price = 25000m, ReorderPoint = 0, ReorderQuantity = 0, IsTrackedInventory = false, IsActive = true, CreatedAt = now },
                new Inventory.Domain.Entities.Product { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Steel I-Beam - 20ft", SKU = "CONST-IB-20", Description = "Structural steel I-beam, 20 foot length, grade A36", Category = "Construction Materials", Cost = 450m, Price = 850m, ReorderPoint = 50, ReorderQuantity = 100, IsActive = true, CreatedAt = now },
                new Inventory.Domain.Entities.Product { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Interactive Smartboard - 75 inch", SKU = "EDU-SB-75", Description = "Interactive touchscreen display", Category = "Education Technology", Cost = 2500m, Price = 4500m, ReorderPoint = 10, ReorderQuantity = 25, IsActive = true, CreatedAt = now },
                new Inventory.Domain.Entities.Product { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Point of Sale Terminal", SKU = "RET-POS-001", Description = "All-in-one touchscreen POS terminal", Category = "Retail Hardware", Cost = 650m, Price = 1200m, ReorderPoint = 20, ReorderQuantity = 40, IsActive = true, CreatedAt = now }
            };
            dbContext.Products.AddRange(products);
            await dbContext.SaveChangesAsync();

            var stockItems = products.Select(p => new Inventory.Domain.Entities.StockItem
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ProductId = p.Id,
                WarehouseId = warehouse.Id,
                QuantityOnHand = p.IsTrackedInventory ? 100 : 0,
                QuantityAllocated = 0,
                AverageCost = p.Cost,
                LastStockDate = now,
                CreatedAt = now
            }).ToList();
            dbContext.StockItems.AddRange(stockItems);

            await dbContext.SaveChangesAsync();
            Console.WriteLine("✓ Seeded Inventory data: 1 warehouse, 1 supplier, 4 products, stock items");
        }
    }
}
