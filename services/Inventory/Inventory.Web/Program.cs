using Inventory.Web.Components;
using Inventory.Application.Services;
using Inventory.Domain.Interfaces;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Shared.UI.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MudBlazor;
using MudBlazor.Services;
using BusinessAsUsual.Application.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container - using Blazor Server to match shell
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Localization infrastructure for shared UI components (e.g. BusinessAsUsual.Shared.UI's
// CustomDataGrid, which injects IStringLocalizer<SharedUIResources>). Inventory.Web does not
// yet localize its own pages, but must still register localization services so the shared
// component resolves without throwing.
builder.Services.AddLocalization();

// Add MudBlazor services
builder.Services.AddMudServices();

// Override MudBlazor's built-in component strings so they follow the explicitly selected UI
// culture cookie rather than geography (see BauMudLocalizer for details).
builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

// Database configuration - SQLite for demo persistence (default), SQL Server for production
builder.Services.AddInventoryDbContext(builder.Configuration);

// Register repositories
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IWarehouseRepository, WarehouseRepository>();
builder.Services.AddScoped<IStockItemRepository, StockItemRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
builder.Services.AddScoped<IInventoryTransactionRepository, InventoryTransactionRepository>();

// Register tenant context for multi-tenant isolation (TenantContextCircuitHandler in the
// shell will populate this per-circuit; standalone runs default to unresolved until set).
builder.Services.AddScoped<ITenantContext, TenantContext>();

// Register services
builder.Services.AddScoped<ProductService>();

// Named HTTP client for the Inventory API
var inventoryApiUrl = builder.Configuration["InventoryApi:Url"] ?? "http://localhost:5142";
builder.Services.AddHttpClient("InventoryApi", client =>
{
    client.BaseAddress = new Uri(inventoryApiUrl);
});

// CORS configuration for iframe embedding
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebShell", policy =>
    {
        policy.WithOrigins(
            "http://localhost:5000",  // Main web shell
            "https://localhost:7000"  // Main web shell HTTPS
        )
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRequestLocalization();
app.UseCors("AllowWebShell");
app.UseAntiforgery();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
