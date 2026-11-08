using Finance.Web.Components;
using Finance.Web.Services;
using BusinessAsUsual.Shared.UI.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MudBlazor;
using MudBlazor.Services;
using ApexCharts;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Localization infrastructure for shared UI components (e.g. BusinessAsUsual.Shared.UI's
// CustomDataGrid, which injects IStringLocalizer<SharedUIResources>). Finance.Web does not
// yet localize its own pages, but must still register localization services so the shared
// component resolves without throwing.
builder.Services.AddLocalization();

// Add MudBlazor
builder.Services.AddMudServices();

// Override MudBlazor's built-in component strings so they follow the explicitly selected UI
// culture cookie rather than geography (see BauMudLocalizer for details).
builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

// Add ApexCharts
builder.Services.AddApexCharts();

// Register tenant context (scoped per request/circuit)
builder.Services.AddScoped<ITenantContext, TenantContext>();
// Singleton AsyncLocal-backed accessor so TenantPropagationHandler (constructed in an
// IHttpClientFactory-managed scope) can safely read the current request's tenant.
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register circuit handler to initialize tenant context
builder.Services.AddScoped<TenantContextCircuitHandler>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler>(sp =>
    sp.GetRequiredService<TenantContextCircuitHandler>());

// Tenant-aware HttpClients: attach TenantPropagationHandler so outgoing requests to
// tenant-enforced APIs (Finance.API, HR.API) carry X-Company-Id/X-Tenant-Db headers.
builder.Services.AddTransient<TenantPropagationHandler>();

// Configure HttpClient for Finance API calls
var financeApiUrl = builder.Configuration["FinanceApi:Url"] ?? "http://localhost:5007";
builder.Services.AddHttpClient("FinanceApi", client =>
{
    client.BaseAddress = new Uri(financeApiUrl);
}).AddHttpMessageHandler<TenantPropagationHandler>();

// Configure HttpClient for HR API calls (for employee lookup)
var hrApiUrl = builder.Configuration["HrService:Url"] ?? "http://localhost:5041";
builder.Services.AddHttpClient("HrApi", client =>
{
    client.BaseAddress = new Uri(hrApiUrl);
}).AddHttpMessageHandler<TenantPropagationHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
