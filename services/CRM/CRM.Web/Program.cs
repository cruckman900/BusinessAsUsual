using CRM.Application.Services;
using CRM.Application.Interfaces;
using CRM.Infrastructure.Persistence;
using CRM.Infrastructure.Services;
using CRM.Web.Components;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Shared.UI.Localization;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MudBlazor;
using MudBlazor.Services;
using ApexCharts;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Localization infrastructure (Stage C of docs/localization/LOCALIZATION_PLAN.md).
// Mirrors the host BusinessAsUsual.Web setup: ResourcesPath is intentionally left unset
// because the marker class CRM.Web.Resources.SharedResources already lives in a namespace
// matching the "Resources" folder, so SDK-default satellite resource resolution works without it.
builder.Services.AddLocalization();

// Kept in sync with BusinessAsUsual.Web.Program.SupportedCultures and the LanguageSelector
// component's language list; used both for RequestLocalizationOptions and to validate incoming
// /culture/set requests below.
var crmSupportedCultureCodes = new[]
{
    "en-US", "en-GB", "es", "fr", "de", "it", "pt-BR", "ja", "zh-CN", "ko"
};

var crmSupportedCultures = crmSupportedCultureCodes.Select(c => new CultureInfo(c)).ToArray();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = crmSupportedCultures;
    options.SupportedUICultures = crmSupportedCultures;
    options.RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    };
});

// Add MudBlazor
builder.Services.AddMudServices();

// Override MudBlazor's built-in component strings (grid pager, filters, column menu, etc.)
// so they follow the explicitly selected UI culture (the .AspNetCore.Culture cookie) instead
// of whatever MudBlazor would otherwise default to. This ensures e.g. a Chinese user physically
// located in the US still sees Chinese MudBlazor text when they've selected zh-CN.
builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

// Add ApexCharts
builder.Services.AddApexCharts();

// Configure HttpClient for API calls
var crmApiUrl = builder.Configuration["CrmApi:Url"] ?? "http://localhost:5004";
builder.Services.AddScoped(sp => new HttpClient 
{ 
    BaseAddress = new Uri(crmApiUrl) 
});

// Database configuration - SQLite for demo persistence (default), SQL Server for production.
// CRM_SQL_CONNECTION_STRING (if set) supplies the production SQL Server connection string.
var crmSqlServerConnectionString = builder.Configuration["CRM_SQL_CONNECTION_STRING"]
    ?? Environment.GetEnvironmentVariable("CRM_SQL_CONNECTION_STRING");
builder.Services.AddCrmDbContext(builder.Configuration, crmSqlServerConnectionString);

// Register tenant context (scoped per request)
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register CRM services (EF-backed, tenant-scoped persistence)
builder.Services.AddScoped<ILeadService, EfLeadService>();
builder.Services.AddScoped<IOpportunityService, EfOpportunityService>();
builder.Services.AddScoped<ICustomerService, EfCustomerService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IActivityService, EfActivityService>();
builder.Services.AddScoped<IEmailTemplateService, EfEmailTemplateService>();
builder.Services.AddScoped<ILeadScoringService, LeadScoringService>();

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

// Culture-switching endpoint (mirrors BusinessAsUsual.Web.Program.MapCultureEndpoints). The
// culture cookie written here (CookieRequestCultureProvider.DefaultCookieName, no explicit
// Domain) is a host-only cookie, so it is automatically shared across all module hosts
// (CRM.Web, HR.Web, etc.) running under the same hostname regardless of port, since cookie
// domain-matching ignores port per RFC 6265. This endpoint exists so CRM.Web can also set/accept
// the culture directly if a user lands here without going through the host shell first.
app.MapGet("/culture/set", (string culture, string? returnUrl, HttpContext httpContext) =>
    SetCrmCultureAndRedirect(httpContext, culture, returnUrl, crmSupportedCultureCodes));

app.MapPost("/culture/set", (
    [Microsoft.AspNetCore.Mvc.FromForm] string culture,
    [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
    HttpContext httpContext) => SetCrmCultureAndRedirect(httpContext, culture, returnUrl, crmSupportedCultureCodes))
    .DisableAntiforgery();

app.Run();

static IResult SetCrmCultureAndRedirect(HttpContext httpContext, string culture, string? returnUrl, string[] supportedCultures)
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
