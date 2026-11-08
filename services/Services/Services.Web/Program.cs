using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using BusinessAsUsual.Shared.UI.Localization;
using MudBlazor;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Localization infrastructure for shared UI components (e.g. BusinessAsUsual.Shared.UI's
// CustomDataGrid, which injects IStringLocalizer<SharedUIResources>). Services.Web does not
// yet localize its own pages, but must still register localization services so the shared
// component resolves without throwing.
builder.Services.AddLocalization();

builder.Services.AddMudServices();

// Override MudBlazor's built-in component strings so they follow the explicitly selected UI
// culture cookie rather than geography (see BauMudLocalizer for details).
builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

builder.Services.AddScoped(_ => new System.Net.Http.HttpClient { BaseAddress = new Uri(builder.Configuration["ApiBase"] ?? "https://localhost:5200/") });

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
app.UseStaticFiles();
app.UseRouting();
app.UseRequestLocalization();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");
app.Run();
