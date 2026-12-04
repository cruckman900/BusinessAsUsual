using Inventory.Application.Services;
using Inventory.API.Seeding;
using Inventory.Domain.Interfaces;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Database configuration - SQLite for demo persistence (default), SQL Server for production
var inventorySqlServerConnectionString = Environment.GetEnvironmentVariable("INVENTORY_SQL_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("InventoryConnection");
builder.Services.AddInventoryDbContext(builder.Configuration, inventorySqlServerConnectionString);

// Register repositories
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IWarehouseRepository, WarehouseRepository>();
builder.Services.AddScoped<IStockItemRepository, StockItemRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
builder.Services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();

// Register tenant context for multi-tenant isolation
builder.Services.AddScoped<ITenantContext, TenantContext>();
// Singleton AsyncLocal-backed accessor so TenantPropagationHandler (constructed in an
// IHttpClientFactory-managed scope) can safely read the current request's tenant without
// depending on the Scoped ITenantContext directly. See TenantContextAccessor for rationale.
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register application services
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<WarehouseService>();
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<PurchaseOrderService>();
builder.Services.AddScoped<SupplierService>();

// Event bus (in-process by default, or a real broker when EventBus:Provider=Broker).
// Inventory consumes OrderShipped (Sales) and MaintenancePartsConsumed events.
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddHandler<OrderShippedIntegrationEvent, Inventory.API.EventHandlers.OrderShippedEventHandler>();
    bus.AddHandler<MaintenancePartsConsumedIntegrationEvent, Inventory.API.EventHandlers.MaintenancePartsConsumedEventHandler>();
});

// Register HTTP client for module registration
builder.Services.AddHttpClient<IModuleRegistrationService, ModuleRegistrationService>();

// Keep the module registered (retry on startup + heartbeat to survive registry restarts)
builder.Services.AddHostedService<Inventory.API.Services.ModuleRegistrationHostedService>();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

// Ensure database schema is up to date (SQLite file-based persistence), then seed demo data
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    context.Database.Migrate();
    await new InventorySeeder(context).SeedAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

// Tenant resolution middleware - must come before controllers so repositories can filter by CompanyId
app.UseMiddleware<TenantResolutionMiddleware>();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymousTenant();

// Dev/demo-only endpoint that clears and reseeds the in-memory Inventory database so a
// fresh, fully-populated "tenant" dataset is available every time a user logs in with
// the admin/password demo credentials.
app.MapPost("/api/inventory/tenant-reset", async (InventoryDbContext context) =>
{
    context.PurchaseOrderLines.RemoveRange(context.PurchaseOrderLines);
    context.PurchaseOrders.RemoveRange(context.PurchaseOrders);
    context.CycleCounts.RemoveRange(context.CycleCounts);
    context.StockTransfers.RemoveRange(context.StockTransfers);
    context.StockAdjustments.RemoveRange(context.StockAdjustments);
    context.InventoryTransactions.RemoveRange(context.InventoryTransactions);
    context.StockItems.RemoveRange(context.StockItems);
    context.BinLocations.RemoveRange(context.BinLocations);
    context.Products.RemoveRange(context.Products);
    context.Suppliers.RemoveRange(context.Suppliers);
    context.Warehouses.RemoveRange(context.Warehouses);
    await context.SaveChangesAsync();

    await new InventorySeeder(context).SeedAsync();

    return Results.Ok(new { message = "Inventory tenant database reset and reseeded." });
}).AllowAnonymousTenant();

app.Run();

// Make Program accessible for integration tests
public partial class Program { }

