using Sales.API.Seeding;
using Sales.Application.Services;
using Sales.Domain.Repositories;
using Sales.Infrastructure.Persistence;
using Sales.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.Middleware;
using BusinessAsUsual.Infrastructure.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Database configuration - SQLite for demo persistence (default), SQL Server for production
var salesSqlServerConnectionString = Environment.GetEnvironmentVariable("SALES_SQL_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("SalesConnection");
builder.Services.AddSalesDbContext(builder.Configuration, salesSqlServerConnectionString);

// Register repositories
builder.Services.AddScoped<IQuoteRepository, QuoteRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// Register tenant context for multi-tenant isolation
builder.Services.AddScoped<ITenantContext, TenantContext>();
// Singleton AsyncLocal-backed accessor so TenantPropagationHandler (constructed in an
// IHttpClientFactory-managed scope) can safely read the current request's tenant without
// depending on the Scoped ITenantContext directly. See TenantContextAccessor for rationale.
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register application services
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Event bus (in-process by default, or a real broker when EventBus:Provider=Broker).
// Sales currently only publishes integration events (e.g. OrderConfirmed to Finance,
// OrderCreated to CRM, OrderShipped to Inventory) and has no local handlers.
builder.Services.AddEventBus(builder.Configuration, bus => { });

// Register tenant-aware HTTP clients used for cross-module seed data fetches
builder.Services.AddTransient<TenantPropagationHandler>();
builder.Services.AddHttpClient("InventoryApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Inventory:ApiBaseUrl"] ?? "http://localhost:5142");
}).AddHttpMessageHandler<TenantPropagationHandler>();
builder.Services.AddHttpClient("CrmApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Crm:ApiBaseUrl"] ?? "http://localhost:5004");
}).AddHttpMessageHandler<TenantPropagationHandler>();

// Register HTTP client for module registration
builder.Services.AddHttpClient<IModuleRegistrationService, ModuleRegistrationService>();

// Keep the module registered (retry on startup + heartbeat to survive registry restarts)
builder.Services.AddHostedService<Sales.API.Services.ModuleRegistrationHostedService>();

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

// Ensure database schema is up to date (SQLite file-based persistence)
{
    using var migrationScope = app.Services.CreateScope();
    var migrationContext = migrationScope.ServiceProvider.GetRequiredService<SalesDbContext>();
    migrationContext.Database.Migrate();
}

// Seed database with demo data (idempotent based on seeder implementation)
{
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<SalesDbContext>();
        var httpClientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
        var seeder = new SalesSeeder(context, httpClientFactory);
        await seeder.SeedAsync();
    }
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

// Dev/demo-only endpoint that clears and reseeds the in-memory Sales database so a
// fresh, fully-populated "tenant" dataset is available every time a user logs in with
// the admin/password demo credentials.
app.MapPost("/api/sales/tenant-reset", async (SalesDbContext context, IHttpClientFactory httpClientFactory) =>
{
    context.OrderPayments.RemoveRange(context.OrderPayments);
    context.OrderLineItems.RemoveRange(context.OrderLineItems);
    context.Orders.RemoveRange(context.Orders);
    context.QuoteLineItems.RemoveRange(context.QuoteLineItems);
    context.Quotes.RemoveRange(context.Quotes);
    await context.SaveChangesAsync();

    var seeder = new SalesSeeder(context, httpClientFactory);
    await seeder.SeedAsync();

    return Results.Ok(new { message = "Sales tenant database reset and reseeded." });
}).AllowAnonymousTenant();

app.Run();

// Make Program accessible for integration tests
public partial class Program { }
