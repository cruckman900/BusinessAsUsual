using Finance.Web.Components;
using Finance.Web.Services;
using BusinessAsUsual.Shared.UI.Localization;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MudBlazor;
using MudBlazor.Services;
using ApexCharts;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.Http;
using BusinessAsUsual.Shared.Auth;
using Platform.Infrastructure;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

// Add services to the container
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Localization infrastructure for Finance.Web's own pages (Finance.Web.Resources.SharedResources)
// as well as shared UI components (e.g. BusinessAsUsual.Shared.UI's CustomDataGrid, which injects
// IStringLocalizer<SharedUIResources>).
builder.Services.AddLocalization();

// Kept in sync with BusinessAsUsual.Web.Program.SupportedCultures and the LanguageSelector
// component's language list; used both for RequestLocalizationOptions and to validate incoming
// /culture/set requests below.
var financeSupportedCultureCodes = new[]
{
    "en-US", "en-GB", "es", "fr", "de", "it", "pt-BR", "ja", "zh-CN", "ko"
};

var financeSupportedCultures = financeSupportedCultureCodes.Select(c => new CultureInfo(c)).ToArray();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = financeSupportedCultures;
    options.SupportedUICultures = financeSupportedCultures;
    options.RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    };
});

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

// Register Platform infrastructure (provides PlatformDbContext, required by
// AddSharedCookieAuthentication below for the Data Protection key ring).
builder.Services.AddInfrastructure(builder.Configuration);

// Shared cookie/JWT bridge: Finance.Web is a standalone host that relies on the shell's
// shared auth cookie for identity. Finance.API and HR.API require a JWT bearer token, so the
// Platform-issued token preserved in the shared cookie must be rehydrated into an AsyncLocal
// accessor on every circuit activity and attached as an Authorization header to outgoing calls.
// See docs/JWT_AUTHENTICATION.md.
builder.Services.AddSharedCookieAuthentication(builder.Configuration);
builder.Services.AddSharedAccessTokenAccessor();
builder.Services.AddScoped<SharedAccessTokenCircuitHandler>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler>(sp =>
    sp.GetRequiredService<SharedAccessTokenCircuitHandler>());
builder.Services.AddTransient<BearerTokenPropagationHandler>();

// Configure HttpClient for Finance API calls
var financeApiUrl = builder.Configuration["FinanceApi:Url"] ?? "http://localhost:5007";
builder.Services.AddHttpClient("FinanceApi", client =>
{
    client.BaseAddress = new Uri(financeApiUrl);
}).AddHttpMessageHandler<TenantPropagationHandler>()
  .AddHttpMessageHandler<BearerTokenPropagationHandler>();

// Configure HttpClient for HR API calls (for employee lookup)
var hrApiUrl = builder.Configuration["HrService:Url"] ?? "http://localhost:5041";
builder.Services.AddHttpClient("HrApi", client =>
{
    client.BaseAddress = new Uri(hrApiUrl);
}).AddHttpMessageHandler<TenantPropagationHandler>()
  .AddHttpMessageHandler<BearerTokenPropagationHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Culture-switching endpoint (mirrors BusinessAsUsual.Web.Program.MapCultureEndpoints). The
// culture cookie written here (CookieRequestCultureProvider.DefaultCookieName, no explicit
// Domain) is a host-only cookie, so it is automatically shared across all module hosts
// (CRM.Web, Finance.Web, etc.) running under the same hostname regardless of port, since cookie
// domain-matching ignores port per RFC 6265. This endpoint exists so Finance.Web can also set/accept
// the culture directly if a user lands here without going through the host shell first.
app.MapGet("/culture/set", (string culture, string? returnUrl, HttpContext httpContext) =>
    SetFinanceCultureAndRedirect(httpContext, culture, returnUrl, financeSupportedCultureCodes));

app.MapPost("/culture/set", (
    [Microsoft.AspNetCore.Mvc.FromForm] string culture,
    [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
    HttpContext httpContext) => SetFinanceCultureAndRedirect(httpContext, culture, returnUrl, financeSupportedCultureCodes))
    .DisableAntiforgery();

app.Run();

static IResult SetFinanceCultureAndRedirect(HttpContext httpContext, string culture, string? returnUrl, string[] supportedCultures)
{
    var safeCulture = supportedCultures.Contains(culture, StringComparer.OrdinalIgnoreCase)
        ? culture
        : "en-US";

    httpContext.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(safeCulture)),
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            SameSite = SameSiteMode.Lax
        });

    var redirectTarget = !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/')
        ? returnUrl
        : "/";

    return Results.Redirect(redirectTarget);
}
