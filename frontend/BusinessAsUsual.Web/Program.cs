using Amazon.CloudWatch;
using ApexCharts;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Infrastructure.Monitoring;
using BusinessAsUsual.Shared.UI.Localization;
using BusinessAsUsual.Web.Modules.HR.Services;
using BusinessAsUsual.Web.Services;
using HR.Infrastructure.Extensions;
using LMS.Application;
using LMS.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MudBlazor;
using MudBlazor.Services;
using Platform.Infrastructure;
using Radzen;
using System.Globalization;

namespace BusinessAsUsual.Web
{
    /// <summary>
    /// Entry point for the BusinessAsUsual.Web application.
    /// Initializes services, configures middleware, and launches the Blazor Server runtime.
    /// </summary>
    /// <remarks>
    /// Contributor: Christopher Ruckman  
    /// Created: 2025-10-05  
    /// Tags: #startup #blazor #mudblazor #server #entrypoint  
    /// </remarks>
    public static partial class Program
    {
        /// <summary>
        /// The full set of culture codes the application supports, matching the language list
        /// presented in <see cref="BusinessAsUsual.Web.Components.LanguageSelector"/>. Kept as a
        /// single source of truth here so the culture-switching endpoint can validate incoming
        /// codes and reject anything not in this list.
        /// </summary>
        internal static readonly string[] SupportedCultures =
        {
            "en-US", "en-GB", "es", "fr", "de", "it", "pt-BR", "ja", "zh-CN", "ko"
        };

        /// <summary>
        /// Configures and starts the BusinessAsUsual.Web application.
        /// Sets up Razor Components, MudBlazor services, and request pipeline middleware.
        /// </summary>
        /// <param name="args">Command-line arguments passed to the application.</param>
        /// <returns>A task representing the asynchronous operation of launching the web host.</returns>
        /// <remarks>
        /// Contributor: Christopher Ruckman  
        /// Last updated: 2025-10-05  
        /// Tags: #startup #async #middleware #mudblazor #razorcomponents  
        /// </remarks>
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Configure Kestrel for large file uploads
            builder.WebHost.ConfigureKestrel(serverOptions =>
            {
                serverOptions.Limits.MaxRequestBodySize = 512 * 1024 * 1024; // 512MB
            });

            builder.Services.AddRazorPages();
            builder.Services.AddHttpContextAccessor();

            // Localization infrastructure (Stage A of docs/localization/LOCALIZATION_PLAN.md).
            // NOTE: ResourcesPath is intentionally left unset here. The marker class
            // BusinessAsUsual.Web.Resources.SharedResources already lives in a namespace that
            // matches the "Resources" folder, so ResourceManagerStringLocalizerFactory computes
            // the manifest base name as "BusinessAsUsual.Web.Resources.SharedResources" from the
            // type's full name alone. Setting ResourcesPath = "Resources" here would prepend the
            // folder a second time (producing "BusinessAsUsual.Web.Resources.Resources.SharedResources"),
            // which never matches the embedded resource's LogicalName in the .csproj and causes
            // every IStringLocalizer<SharedResources> lookup to silently fall back to the key name.
            builder.Services.AddLocalization();

            var supportedCultures = SupportedCultures
                .Select(c => new CultureInfo(c))
                .ToArray();

            builder.Services.Configure<RequestLocalizationOptions>(options =>
            {
                options.DefaultRequestCulture = new RequestCulture("en-US");
                options.SupportedCultures = supportedCultures;
                options.SupportedUICultures = supportedCultures;

                // Cookie provider first so an explicit user selection (set via the /culture/set
                // endpoint) always wins; Accept-Language header is kept as a secondary provider
                // for first-time visitors so their browser preference is honored by default.
                options.RequestCultureProviders = new List<IRequestCultureProvider>
                {
                    new CookieRequestCultureProvider(),
                    new AcceptLanguageHeaderRequestCultureProvider()
                };
            });

            builder.Services.AddServerSideBlazor(options =>
            {
                options.DetailedErrors = true; // Enable detailed error messages for debugging
                options.DisconnectedCircuitMaxRetained = 100;
                options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(3);
                options.JSInteropDefaultCallTimeout = TimeSpan.FromMinutes(1);
                options.MaxBufferedUnacknowledgedRenderBatches = 10;
            })
            .AddHubOptions(options =>
            {
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
                options.HandshakeTimeout = TimeSpan.FromSeconds(30);
                options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                options.MaximumReceiveMessageSize = 512 * 1024 * 1024; // 512MB for large file uploads
            });
            builder.Services.AddMudServices();

            // Override MudBlazor's built-in component strings (grid pager, filters, column
            // menu, etc.) so they follow the explicitly selected UI culture (the
            // .AspNetCore.Culture cookie) instead of geography. See BauMudLocalizer.
            builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

            // Add Radzen components for LMS rich-text editor
            builder.Services.AddRadzenComponents();

            // Add ApexCharts for CRM reports
            builder.Services.AddApexCharts();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
            });

            // Cookie authentication: the real signed-in identity for the shell. Sign-in/out
            // happens via the /account/login and /account/logout minimal API endpoints (a
            // Blazor Server circuit cannot call HttpContext.SignInAsync directly - it requires
            // a real HTTP request/response, not a SignalR message).
            builder.Services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
                {
                    options.LoginPath = "/";
                    options.AccessDeniedPath = "/";
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                    options.Cookie.Name = "BusinessAsUsual.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                });

            // Register ThemeContext as a singleton (global theme state)
            builder.Services.AddSingleton<ThemeContext>();

            // Register theme sync service for iframe modules
            builder.Services.AddScoped<BusinessAsUsual.Web.Themes.ThemeSyncService>();

            // Register Scoped services
            builder.Services.AddScoped<CircuitHandler, LoggingCircuitHandler>();

            // Register Authentication Service and State Provider. AuthenticationService keeps
            // the per-circuit UserSession (company/tenant context, display info) populated from
            // the real ASP.NET Core cookie principal by CookieAuthenticationStateProvider, which
            // is the actual source of truth for IsAuthenticated/claims.
            builder.Services.AddScoped<BusinessAsUsual.Web.Services.AuthenticationService>();
            builder.Services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider, CookieAuthenticationStateProvider>();

            // Register tenant database reset service - clears and reseeds all correlating
            // module databases whenever a user logs in with the admin/password demo credentials.
            builder.Services.AddScoped<TenantDatabaseResetService>();

            // Register the DelegatingHandler that auto-attaches X-Company-Id/X-Tenant-Db/X-User-Id
            // headers (from the current circuit's ITenantContext) to outgoing requests. Attach via
            // .AddHttpMessageHandler<TenantPropagationHandler>() on every named/typed HttpClient
            // that calls a tenant-enforced downstream API (see TenantResolutionMiddleware).
            builder.Services.AddTransient<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();
            builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

            // Register Platform module services
            builder.Services.AddScoped<Platform.Web.Services.ToastService>();
            builder.Services.AddScoped<Platform.Web.Services.SmartDefaultsService>();

            // DI Registration
            builder.Services.AddScoped<IHRService, HRService>();

            // Register Module Discovery Service
            builder.Services.AddHttpClient<IModuleDiscoveryService, ModuleDiscoveryService>();

            // Register named HttpClient for the AI microservice (services/AI/AI.Api).
            // The floating AI assistant resolves this via IHttpClientFactory so a bare
            // HttpClient is never required from DI (which Blazor Server does not provide).
            var aiServiceUrl = builder.Configuration["AiService:Url"] ?? "http://localhost:5300";
            builder.Services.AddHttpClient("AiApi", client =>
            {
                client.BaseAddress = new Uri(aiServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            });

            // Register named HttpClient for the HR microservice (services/HR/HR.API).
            // The footer time-clock widget resolves this via IHttpClientFactory to POST
            // punches to HR, which records timesheets and drives the HR -> Finance flow.
            var hrServiceUrl = builder.Configuration["HrService:Url"] ?? "http://localhost:5041";
            builder.Services.AddHttpClient("HrApi", client =>
            {
                client.BaseAddress = new Uri(hrServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register named HttpClient for the Finance microservice (services/Finance/Finance.API).
            // The Pay Runs page reaches payroll data over HTTP because the PayrollDataStore /
            // TimesheetSubmittedHandler live in the Finance.API process, not in this frontend host.
            var financeServiceUrl = builder.Configuration["FinanceService:Url"] ?? "http://localhost:5007";
            builder.Services.AddHttpClient("FinanceApi", client =>
            {
                client.BaseAddress = new Uri(financeServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register named HttpClient for the Inventory microservice
            var inventoryServiceUrl = builder.Configuration["InventoryService:Url"] ?? "http://localhost:5142";
            builder.Services.AddHttpClient("InventoryApi", client =>
            {
                client.BaseAddress = new Uri(inventoryServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register LMS Service for integrated learning module (using repositories, not HTTP)
            builder.Services.AddScoped<ILMSService, LMSService>();

            // Register named HttpClient for the Sales microservice
            var salesServiceUrl = builder.Configuration["SalesApi:Url"] ?? "http://localhost:5143";
            builder.Services.AddHttpClient("SalesApi", client =>
            {
                client.BaseAddress = new Uri(salesServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register named HttpClient for the CRM microservice
            var crmServiceUrl = builder.Configuration["CrmApi:Url"] ?? "http://localhost:5004";
            builder.Services.AddHttpClient("CrmApi", client =>
            {
                client.BaseAddress = new Uri(crmServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register named HttpClient for the Services microservice
            var servicesServiceUrl = builder.Configuration["ServicesApi:Url"] ?? "http://localhost:7286";
            builder.Services.AddHttpClient("ServicesApi", client =>
            {
                client.BaseAddress = new Uri(servicesServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register named HttpClient for the Platform microservice
            var platformServiceUrl = builder.Configuration["PlatformApi:Url"] ?? "http://localhost:7400";
            builder.Services.AddHttpClient("PlatformApi", client =>
            {
                client.BaseAddress = new Uri(platformServiceUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<BusinessAsUsual.Infrastructure.Http.TenantPropagationHandler>();

            // Register named HttpClient for the backend provisioning API (BusinessAsUsual.API).
            // Used by the login/splash page to fetch the list of provisioned tenants/companies.
            builder.Services.AddHttpClient("ProvisioningApi", client =>
            {
                client.BaseAddress = new Uri(
                    builder.Configuration["ApiBaseUrl"]
                    ?? "https://localhost:5001" // fallback for dev
                );
                client.Timeout = TimeSpan.FromSeconds(5);
            });

            // Register Master Navigation Orchestrator
            builder.Services.AddScoped<ModuleRouteInterceptor>();

            // Register HR Module services (for embedded HR.Web components)
            RegisterHRModuleServices(builder.Services, builder.Configuration);

            // Register CRM Module services (for embedded CRM.Web components)
            RegisterCRMModuleServices(builder.Services, builder.Configuration);

            // Register CRM Lead Scoring Service
            builder.Services.AddScoped<CRM.Application.Services.ILeadScoringService, CRM.Application.Services.LeadScoringService>();

            // Register Services Module services (for embedded Services.Web components)
            RegisterServicesModuleServices(builder.Services, builder.Configuration);

            // Register Platform Module services (for embedded Platform.Web components)
            RegisterPlatformModuleServices(builder.Services, builder.Configuration);

            // Register Sales Module services (for embedded Sales.Web components)
            RegisterSalesModuleServices(builder.Services, builder.Configuration);

            // Register Inventory Module services (for embedded Inventory.Web components)
            RegisterInventoryModuleServices(builder.Services, builder.Configuration);

            // Register LMS Module services for integrated course builder
            builder.Services.AddLMSApplication();
            builder.Services.AddLMSInfrastructure(builder.Configuration);

            // Register EventBus for LMS integration events
            builder.Services.AddInProcessEventBus();

            if (builder.Environment.IsProduction())
            {
                builder.Services.AddAWSService<IAmazonCloudWatch>();
                builder.Services.AddSingleton<IMetricPublisher, CloudWatchMetricPublisher>();
            }

            builder.Services.AddControllers(); // tiny MVC controller for testing errors and metrics

            // Register Circuit Logging
            builder.Logging.SetMinimumLevel(LogLevel.Debug);
            builder.Logging.AddConsole();

            // Register Razor Components and MudBlazor services

            var app = builder.Build();

            // Initialize LMS database in all environments (migrations only, no seed data in production)
            await InitializeLMSDatabaseAsync(app.Services);

            // Apply SQLite migrations for other modules (idempotent) before seeding
            await MigrateModuleDatabaseAsync<HR.Infrastructure.Persistence.HRDbContext>(app.Services, "HR");
            await MigrateModuleDatabaseAsync<Sales.Infrastructure.Persistence.SalesDbContext>(app.Services, "Sales");
            await MigrateModuleDatabaseAsync<Inventory.Infrastructure.Persistence.InventoryDbContext>(app.Services, "Inventory");
            await MigrateModuleDatabaseAsync<global::Services.Infrastructure.Data.ServicesDbContext>(app.Services, "Services");
            await MigrateModuleDatabaseAsync<CRM.Infrastructure.Persistence.CrmDbContext>(app.Services, "CRM");
            await MigrateModuleDatabaseAsync<Platform.Infrastructure.Data.PlatformDbContext>(app.Services, "Platform");

            // Seed HR data in development
            if (app.Environment.IsDevelopment())
            {
                await SeedHRDataAsync(app.Services);
                await SeedLMSDataAsync(app.Services);
                await SeedInventoryDataAsync(app.Services);
                await SeedSalesDataAsync(app.Services);
                await SeedServicesDataAsync(app.Services);
                await SeedCRMDataAsync(app.Services);
            }

            if (app.Environment.IsProduction())
            {
                app.UseMiddleware<RequestMetricsMiddleware>();
            }

            // Configure middleware for production environments
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error", createScopeForErrors: true);
                app.UseHsts();
            }

            // Map static assets and Razor components
            app.UseStaticFiles();

            app.UseRequestLocalization();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseAntiforgery();

            app.UseHttpsRedirection();

            app.MapControllers(); // Map MVC controllers for API endpoints for testing purposes

            MapAccountEndpoints(app);

            MapCultureEndpoints(app);

            // Map LMS certificate PDF endpoint
            app.MapGet("/certificates/{certificateId:guid}", async (Guid certificateId, LMS.Application.Services.ICertificatePdfService pdfService, LMS.Domain.Repositories.ICertificateRepository certRepo) =>
            {
                var certificate = await certRepo.GetByIdAsync(certificateId);
                if (certificate == null)
                {
                    return Results.NotFound("Certificate not found");
                }

                try
                {
                    var pdfBytes = await pdfService.GenerateCertificatePdfAsync(certificateId);

                    return Results.File(pdfBytes, "application/pdf", $"Certificate-{certificate.CertificateNumber}.pdf");
                }
                catch (Exception ex)
                {
                    return Results.Problem($"Error generating certificate: {ex.Message}");
                }
            });

            app.MapBlazorHub();
            app.MapFallbackToPage("/_Host");

            // Launch the application
            await app.RunAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Maps the real cookie sign-in/sign-out endpoints. A Blazor Server circuit cannot call
        /// <c>HttpContext.SignInAsync</c>/<c>SignOutAsync</c> directly (there is no real
        /// request/response outside of the initial connection), so the login widget on
        /// <c>Home.razor</c> (the splash page at <c>/</c>) posts a normal (non-Blazor) HTML form
        /// to <c>/account/login</c>, which verifies credentials via Platform's
        /// <see cref="Platform.Application.Interfaces.IAuthService"/>, issues the cookie from the
        /// resulting JWT's claims, and redirects back into the app.
        /// </summary>
        private static void MapAccountEndpoints(WebApplication app)
        {
            app.MapPost("/account/login", async (
                HttpContext httpContext,
                [Microsoft.AspNetCore.Mvc.FromForm] string username,
                [Microsoft.AspNetCore.Mvc.FromForm] string password,
                [Microsoft.AspNetCore.Mvc.FromForm] Guid companyId,
                [Microsoft.AspNetCore.Mvc.FromForm] string companyName,
                [Microsoft.AspNetCore.Mvc.FromForm] string tenantDbName,
                [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
                Platform.Application.Interfaces.IAuthService authService,
                ITenantContext tenantContext,
                TenantDatabaseResetService tenantResetService) =>
            {
                var result = await authService.LoginAsync(new Platform.Application.DTOs.LoginRequestDto
                {
                    Username = username,
                    Password = password,
                    CompanyId = companyId
                });

                if (result == null)
                {
                    return Results.Redirect($"/?error=1{(string.IsNullOrEmpty(returnUrl) ? "" : $"&returnUrl={Uri.EscapeDataString(returnUrl)}")}");
                }

                // Apply the selected tenant for this request and refresh all correlating module
                // "tenant" databases so the demo always starts from a clean, fully-populated
                // dataset (no stale/empty tables). Must happen here (server-side, pre-redirect)
                // rather than in the old Blazor circuit, since a full page navigation discards
                // that circuit and starts a new one once the cookie redirect completes.
                tenantContext.SetContext(companyId, tenantDbName);
                await tenantResetService.ResetAllAsync(companyId, tenantDbName);

                var claims = new List<System.Security.Claims.Claim>
                {
                    new(System.Security.Claims.ClaimTypes.Name, result.User.Username),
                    new(System.Security.Claims.ClaimTypes.NameIdentifier, result.User.Id.ToString()),
                    new(System.Security.Claims.ClaimTypes.Email, result.User.Email),
                    new(System.Security.Claims.ClaimTypes.Role, result.User.Roles.Count > 0 ? result.User.Roles[0].Name : "User"),
                    new("FullName", result.User.FullName),
                    new("company_id", companyId.ToString()),
                    new("company_name", companyName),
                    new("tenant_db", tenantDbName)
                };
                claims.AddRange(result.Permissions.Select(p => new System.Security.Claims.Claim("permission", p)));

                var identity = new System.Security.Claims.ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new System.Security.Claims.ClaimsPrincipal(identity);

                await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new Microsoft.AspNetCore.Authentication.AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = result.ExpiresAt
                });

                return Results.Redirect(string.IsNullOrEmpty(returnUrl) ? "/dashboard" : returnUrl);
            }).DisableAntiforgery();

            app.MapGet("/account/logout", async (HttpContext httpContext) =>
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/");
            });

            app.MapPost("/account/logout", async (HttpContext httpContext) =>
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/");
            }).DisableAntiforgery();
        }

        /// <summary>
        /// Maps the culture-switching endpoint used by
        /// <see cref="BusinessAsUsual.Web.Components.LanguageSelector"/>. Blazor Server cannot
        /// hot-swap <see cref="CultureInfo.CurrentUICulture"/> for an already-running circuit,
        /// so changing language performs a real HTTP round-trip: this endpoint writes the
        /// standard ASP.NET Core culture cookie (read by <c>UseRequestLocalization</c> on the
        /// next request) and redirects back to the page the user was on, which triggers a full
        /// page reload and a brand-new circuit that starts with the newly selected culture
        /// already applied.
        /// </summary>
        private static void MapCultureEndpoints(WebApplication app)
        {
            app.MapGet("/culture/set", (
                string culture,
                string? returnUrl,
                HttpContext httpContext) => SetCultureAndRedirect(httpContext, culture, returnUrl));

            app.MapPost("/culture/set", (
                [Microsoft.AspNetCore.Mvc.FromForm] string culture,
                [Microsoft.AspNetCore.Mvc.FromForm] string? returnUrl,
                HttpContext httpContext) => SetCultureAndRedirect(httpContext, culture, returnUrl))
                .DisableAntiforgery();
        }

        private static IResult SetCultureAndRedirect(HttpContext httpContext, string culture, string? returnUrl)
        {
            var safeCulture = SupportedCultures.Contains(culture, StringComparer.OrdinalIgnoreCase)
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

        /// <summary>
        /// Registers HR module services needed for embedded HR.Web components.
        /// </summary>
        private static void RegisterHRModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            // Database configuration - SQLite for demo persistence (default), SQL Server for production
            HR.Infrastructure.Persistence.HRDbContextRegistration.AddHRDbContext(services, configuration);

            // Register tenant context (scoped per request/circuit). Resolves the default demo
            // tenant immediately upon construction so the static prerender pass of
            // @rendermode InteractiveServer pages - which runs before any SignalR circuit exists
            // and therefore before TenantContextCircuitHandler.OnCircuitOpenedAsync fires - still
            // has a resolved tenant available for outgoing HttpClient calls. Without this, that
            // prerender pass's API calls carry no tenant headers and are rejected with 401 by
            // TenantResolutionMiddleware, even though the page then loads fine moments later once
            // the circuit connects (the "flash of dashboard then error page" symptom).
            services.AddScoped<BusinessAsUsual.Application.Services.ITenantContext>(sp =>
                new BusinessAsUsual.Application.Services.TenantContext(
                    sp.GetRequiredService<ITenantContextAccessor>(),
                    new BusinessAsUsual.Application.Services.TenantSnapshot(
                        BusinessAsUsual.Web.Services.AuthenticationService.DefaultCompanyId,
                        BusinessAsUsual.Web.Services.AuthenticationService.DefaultTenantDbName,
                        null)));

            // Register circuit handler to initialize tenant context
            services.AddScoped<BusinessAsUsual.Web.Services.TenantContextCircuitHandler>();
            services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler>(sp => 
                sp.GetRequiredService<BusinessAsUsual.Web.Services.TenantContextCircuitHandler>());

            // Register repositories
            services.AddScoped<HR.Domain.Repositories.IEmployeeRepository, HR.Infrastructure.Repositories.EmployeeRepository>();
            services.AddScoped<HR.Domain.Repositories.IDepartmentRepository, HR.Infrastructure.Repositories.DepartmentRepository>();
            services.AddScoped<HR.Domain.Repositories.IApplicantRepository, HR.Infrastructure.Repositories.ApplicantRepository>();
            services.AddScoped<HR.Domain.Repositories.IPerformanceReviewRepository, HR.Infrastructure.Repositories.PerformanceReviewRepository>();
            services.AddScoped<HR.Domain.Repositories.ICourseRepository, HR.Infrastructure.Repositories.CourseRepository>();
            services.AddScoped<HR.Domain.Repositories.ICompensationRepository, HR.Infrastructure.Repositories.CompensationRepository>();
            services.AddScoped<HR.Domain.Repositories.ITimeOffRequestRepository, HR.Infrastructure.Repositories.TimeOffRequestRepository>();
            services.AddScoped<HR.Domain.Repositories.IEmployeeDemographicsRepository, HR.Infrastructure.Repositories.EmployeeDemographicsRepository>();

            // Register services
            services.AddScoped<HR.Application.Services.IEmployeeService, HR.Application.Services.EmployeeService>();
            services.AddScoped<HR.Application.Services.IDepartmentService, HR.Application.Services.DepartmentService>();
            services.AddScoped<HR.Application.Services.IExportService, HR.Application.Services.ExportService>();
            services.AddScoped<HR.Application.Services.IApplicantService, HR.Application.Services.ApplicantService>();
            services.AddScoped<HR.Application.Services.IPerformanceReviewService, HR.Application.Services.PerformanceReviewService>();
            services.AddScoped<HR.Application.Services.ICourseService, HR.Application.Services.CourseService>();
            services.AddScoped<HR.Application.Services.ICompensationService, HR.Application.Services.CompensationService>();
            services.AddScoped<HR.Application.Services.ITimeOffService, HR.Application.Services.TimeOffService>();
            services.AddScoped<HR.Application.Services.IEmployeeDemographicsService, HR.Application.Services.EmployeeDemographicsService>();
        }

        /// <summary>
        /// Registers CRM module services and infrastructure for embedded CRM.Web components.
        /// Configures in-memory database for development and SQL Server for production.
        /// </summary>
        private static void RegisterCRMModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            // Database configuration - SQLite for demo persistence (default), SQL Server for production
            CRM.Infrastructure.Persistence.CrmDbContextRegistration.AddCrmDbContext(services, configuration);

            // Register CRM services (EF-backed, tenant-scoped persistence)
            services.AddScoped<CRM.Application.Services.ILeadService, CRM.Infrastructure.Services.EfLeadService>();
            services.AddScoped<CRM.Application.Services.IOpportunityService, CRM.Infrastructure.Services.EfOpportunityService>();
            services.AddScoped<CRM.Application.Services.ICustomerService, CRM.Infrastructure.Services.EfCustomerService>();
            services.AddScoped<CRM.Application.Interfaces.IReportService, CRM.Application.Services.ReportService>();
            services.AddScoped<CRM.Application.Interfaces.IActivityService, CRM.Infrastructure.Services.EfActivityService>();
            services.AddScoped<CRM.Application.Interfaces.IEmailTemplateService, CRM.Infrastructure.Services.EfEmailTemplateService>();
        }

        /// <summary>
        /// Registers Services module services for embedded Services.Web components.
        /// Uses a real repository-backed service so seeded Service Catalog data surfaces in the shell.
        /// </summary>
        private static void RegisterServicesModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            var useInMemory = configuration.GetValue<bool>("UseInMemoryDatabase", true);

            if (useInMemory)
            {
                services.AddDbContext<global::Services.Infrastructure.Data.ServicesDbContext>(options =>
                    options.UseInMemoryDatabase("Services_Shell"));
            }
            else
            {
                var connectionString = configuration.GetConnectionString("ServicesDatabase")
                    ?? "Server=localhost;Database=BusinessAsUsual_Services;Trusted_Connection=True;TrustServerCertificate=True;";
                services.AddDbContext<global::Services.Infrastructure.Data.ServicesDbContext>(options =>
                    options.UseSqlServer(connectionString));
            }

            services.AddScoped<global::Services.Domain.Interfaces.IServiceRepository, global::Services.Infrastructure.Repositories.ServiceRepository>();
            services.AddScoped<global::Services.Application.Services.IServiceService, global::Services.Application.Services.ServiceCatalogService>();
        }

        /// <summary>
        /// Registers Platform module services for embedded Platform.Web components.
        /// Uses real repository-backed services against PlatformDbContext.
        /// </summary>
        private static void RegisterPlatformModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            // Register Platform infrastructure services (import, schema introspection, etc.)
            services.AddInfrastructure(configuration);

            // Register HR tables for import functionality
            ImportServiceExtensions.RegisterHRTablesForImport();

            // Register Platform tenant context adapter (bridges BusinessAsUsual tenant context to Platform interfaces)
            services.AddScoped<Platform.Application.Interfaces.ITenantContextProvider, BusinessAsUsual.Web.Services.PlatformTenantContextAdapter>();

            // Register Platform application services
            services.AddScoped<Platform.Application.Interfaces.IUserService, Platform.Application.Services.UserService>();
            services.AddScoped<Platform.Application.Interfaces.IRoleService, Platform.Application.Services.RoleService>();
            services.AddScoped<Platform.Application.Interfaces.IPermissionService, Platform.Application.Services.PermissionService>();
            services.AddScoped<Platform.Application.Interfaces.IUserPermissionService, Platform.Application.Services.UserPermissionService>();
            services.AddScoped<Platform.Application.Interfaces.IPermissionResolutionService, Platform.Application.Services.PermissionResolutionService>();
            services.AddScoped<Platform.Application.Interfaces.IAuthService, Platform.Application.Services.AuthService>();
        }

        /// <summary>
        /// Registers Sales module services for embedded Sales.Web components.
        /// Uses real repository-backed services so seeded quotes/orders surface in the shell.
        /// </summary>
        private static void RegisterSalesModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            // Database configuration - SQLite for demo persistence (default), SQL Server for production
            Sales.Infrastructure.Persistence.SalesDbContextRegistration.AddSalesDbContext(services, configuration);

            services.AddScoped<Sales.Domain.Repositories.IOrderRepository, Sales.Infrastructure.Repositories.OrderRepository>();
            services.AddScoped<Sales.Domain.Repositories.IQuoteRepository, Sales.Infrastructure.Repositories.QuoteRepository>();

            services.AddScoped<Sales.Application.Services.IOrderService, Sales.Application.Services.OrderService>();
            services.AddScoped<Sales.Application.Services.IQuoteService, Sales.Application.Services.QuoteService>();
        }

        /// <summary>
        /// Registers Inventory module services for embedded Inventory.Web components.
        /// Uses real repository-backed services so seeded products/warehouses/etc. surface in the shell.
        /// </summary>
        private static void RegisterInventoryModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            // Database configuration - SQLite for demo persistence (default), SQL Server for production
            Inventory.Infrastructure.Persistence.InventoryDbContextRegistration.AddInventoryDbContext(services, configuration);

            services.AddScoped<Inventory.Domain.Interfaces.IProductRepository, Inventory.Infrastructure.Repositories.ProductRepository>();
            services.AddScoped<Inventory.Domain.Interfaces.IStockItemRepository, Inventory.Infrastructure.Repositories.StockItemRepository>();
            services.AddScoped<Inventory.Domain.Interfaces.IWarehouseRepository, Inventory.Infrastructure.Repositories.WarehouseRepository>();
            services.AddScoped<Inventory.Domain.Interfaces.ISupplierRepository, Inventory.Infrastructure.Repositories.SupplierRepository>();
            services.AddScoped<Inventory.Domain.Interfaces.IPurchaseOrderRepository, Inventory.Infrastructure.Repositories.PurchaseOrderRepository>();
            services.AddScoped<Inventory.Domain.Interfaces.IInventoryTransactionRepository, Inventory.Infrastructure.Repositories.InventoryTransactionRepository>();

            services.AddScoped<Inventory.Application.Services.IInventoryService, Inventory.Application.Services.InventoryService>();
        }

        /// <summary>
        /// Seeds sample HR data in development mode.
        /// </summary>
#pragma warning disable CS0618 // Type or member is obsolete - intentionally using legacy fields for seed data
        internal static async Task SeedHRDataAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<HR.Infrastructure.Persistence.HRDbContext>();

            // Clear existing data if needed (for development/testing)
            if (dbContext.Employees.Any() || dbContext.Departments.Any())
            {
                return; // Skip seeding if data exists
            }

            // Define stable Guid IDs for employees and departments
            var emp001 = Guid.Parse("10000001-0000-0000-0000-000000000001");
            var emp002 = Guid.Parse("10000002-0000-0000-0000-000000000002");
            var emp003 = Guid.Parse("10000003-0000-0000-0000-000000000003");
            var emp004 = Guid.Parse("10000004-0000-0000-0000-000000000004");
            var emp005 = Guid.Parse("10000005-0000-0000-0000-000000000005");
            var emp006 = Guid.Parse("10000006-0000-0000-0000-000000000006");
            var emp007 = Guid.Parse("10000007-0000-0000-0000-000000000007");

            var dept001 = Guid.Parse("20000001-0000-0000-0000-000000000001");
            var dept002 = Guid.Parse("20000002-0000-0000-0000-000000000002");
            var dept003 = Guid.Parse("20000003-0000-0000-0000-000000000003");
            var dept004 = Guid.Parse("20000004-0000-0000-0000-000000000004");
            var dept005 = Guid.Parse("20000005-0000-0000-0000-000000000005");
            var dept006 = Guid.Parse("20000006-0000-0000-0000-000000000006");
            var dept007 = Guid.Parse("20000007-0000-0000-0000-000000000007");

            // Step 1: Create Employees (without department assignments yet)
            var employees = new[]
            {
                new HR.Domain.Entities.Employee
                {
                    Id = emp001,
                    FirstName = "John",
                    LastName = "Smith",
                    Email = "john.smith@company.com",
                    PersonalEmail = "jsmith@email.com",
                    PhoneNumber = "555-0101",
                    DateOfBirth = new DateTime(1985, 3, 15),
                    Department = "Engineering",  // Legacy field
                    JobTitle = "Senior Software Engineer",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddYears(-2),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Seattle Office",
                    SalaryGrade = "L4",
                    AddressLine1 = "123 Tech Street",
                    City = "Seattle",
                    State = "WA",
                    PostalCode = "98101",
                    Country = "USA",
                    EmergencyContactName = "Jane Smith",
                    EmergencyContactPhone = "555-0199",
                    EmergencyContactRelationship = "Spouse"
                },
                new HR.Domain.Entities.Employee
                {
                    Id = emp002,
                    FirstName = "Sarah",
                    LastName = "Johnson",
                    Email = "sarah.johnson@company.com",
                    PersonalEmail = "sjohnson@email.com",
                    PhoneNumber = "555-0102",
                    DateOfBirth = new DateTime(1988, 7, 22),
                    Department = "Sales",  // Legacy field
                    JobTitle = "Sales Manager",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddYears(-1).AddMonths(-6),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Seattle Office",
                    SalaryGrade = "M2",
                    AddressLine1 = "456 Market Ave",
                    City = "Seattle",
                    State = "WA",
                    PostalCode = "98102",
                    Country = "USA",
                    EmergencyContactName = "Mike Johnson",
                    EmergencyContactPhone = "555-0198",
                    EmergencyContactRelationship = "Sibling"
                },
                new HR.Domain.Entities.Employee
                {
                    Id = emp003,
                    FirstName = "Michael",
                    LastName = "Williams",
                    Email = "michael.williams@company.com",
                    PhoneNumber = "555-0103",
                    DateOfBirth = new DateTime(1982, 11, 5),
                    Department = "Marketing",  // Legacy field
                    JobTitle = "Marketing Director",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddMonths(-6),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Remote",
                    SalaryGrade = "M3",
                    City = "Portland",
                    State = "OR",
                    Country = "USA"
                },
                new HR.Domain.Entities.Employee
                {
                    Id = emp004,
                    FirstName = "Emily",
                    LastName = "Davis",
                    Email = "emily.davis@company.com",
                    PhoneNumber = "555-0104",
                    DateOfBirth = new DateTime(1990, 1, 18),
                    Department = "Human Resources",  // Legacy field
                    JobTitle = "HR Specialist",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddYears(-3),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Seattle Office",
                    SalaryGrade = "L3",
                    City = "Seattle",
                    State = "WA",
                    Country = "USA"
                },
                new HR.Domain.Entities.Employee
                {
                    Id = emp005,
                    FirstName = "David",
                    LastName = "Martinez",
                    Email = "david.martinez@company.com",
                    PhoneNumber = "555-0105",
                    DateOfBirth = new DateTime(1987, 9, 30),
                    Department = "Finance",  // Legacy field
                    JobTitle = "Financial Analyst",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddMonths(-9),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Seattle Office",
                    SalaryGrade = "L4",
                    City = "Seattle",
                    State = "WA",
                    Country = "USA"
                },
                new HR.Domain.Entities.Employee
                {
                    Id = emp006,
                    FirstName = "Lisa",
                    LastName = "Anderson",
                    Email = "lisa.anderson@company.com",
                    PhoneNumber = "555-0106",
                    DateOfBirth = new DateTime(1984, 4, 12),
                    Department = "Engineering",  // Legacy field
                    JobTitle = "Engineering Manager",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddYears(-4),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Seattle Office",
                    SalaryGrade = "M2",
                    City = "Seattle",
                    State = "WA",
                    Country = "USA"
                },
                new HR.Domain.Entities.Employee
                {
                    Id = emp007,
                    FirstName = "Robert",
                    LastName = "Taylor",
                    Email = "robert.taylor@company.com",
                    PhoneNumber = "555-0107",
                    DateOfBirth = new DateTime(1992, 6, 8),
                    Department = "Sales",  // Legacy field
                    JobTitle = "Account Executive",
                    EmploymentType = HR.Domain.Entities.EmploymentType.FullTime,
                    HireDate = DateTime.Now.AddMonths(-3),
                    Status = HR.Domain.Entities.EmploymentStatus.Active,
                    WorkLocation = "Remote",
                    SalaryGrade = "L2",
                    City = "Austin",
                    State = "TX",
                    Country = "USA"
                }
            };

            // Set manager relationships
            employees[0].ManagerId = emp006;  // John reports to Lisa (Engineering Manager)
            employees[1].ManagerId = null;       // Sarah is a manager
            employees[2].ManagerId = null;       // Michael is a director
            employees[3].ManagerId = null;       // Emily is independent
            employees[4].ManagerId = null;       // David is independent
            employees[5].ManagerId = null;       // Lisa is a manager
            employees[6].ManagerId = emp002;  // Robert reports to Sarah (Sales Manager)

            var demoCompanyId = BusinessAsUsual.Infrastructure.SeedData.DemoTenant.CompanyId;
            foreach (var employee in employees)
            {
                employee.CompanyId = demoCompanyId;
            }

            dbContext.Employees.AddRange(employees);
            await dbContext.SaveChangesAsync();

            // Step 2: Create Departments
            var departments = new[]
            {
                new HR.Domain.Entities.Department
                {
                    Id = dept001,
                    Name = "Engineering",
                    Description = "Software development and technical operations",
                    Code = "ENG",
                    Location = "Seattle Office",
                    CostCenter = "CC-1000",
                    IsActive = true,
                    ManagerEmployeeId = emp006  // Lisa Anderson - legacy field
                    // Note: EmployeeCount is now calculated dynamically from EmployeeDepartments
                },
                new HR.Domain.Entities.Department
                {
                    Id = dept002,
                    Name = "Sales",
                    Description = "Customer acquisition and account management",
                    Code = "SAL",
                    Location = "Seattle Office",
                    CostCenter = "CC-2000",
                    IsActive = true,
                    ManagerEmployeeId = emp002  // Sarah Johnson - legacy field
                    // Note: EmployeeCount is now calculated dynamically
                },
                new HR.Domain.Entities.Department
                {
                    Id = dept003,
                    Name = "Marketing",
                    Description = "Brand management and promotional campaigns",
                    Code = "MKT",
                    Location = "Remote",
                    CostCenter = "CC-3000",
                    IsActive = true,
                    ManagerEmployeeId = emp003  // Michael Williams - legacy field
                    // Note: EmployeeCount is now calculated dynamically
                },
                new HR.Domain.Entities.Department
                {
                    Id = dept004,
                    Name = "Human Resources",
                    Description = "Employee relations and talent management",
                    Code = "HR",
                    Location = "Seattle Office",
                    CostCenter = "CC-4000",
                    IsActive = true,
                    ManagerEmployeeId = emp004  // Emily Davis - legacy field
                    // Note: EmployeeCount is now calculated dynamically
                },
                new HR.Domain.Entities.Department
                {
                    Id = dept005,
                    Name = "Finance",
                    Description = "Financial planning and accounting",
                    Code = "FIN",
                    Location = "Seattle Office",
                    CostCenter = "CC-5000",
                    IsActive = true,
                    ManagerEmployeeId = emp005  // David Martinez - legacy field
                    // Note: EmployeeCount is now calculated dynamically
                },
                new HR.Domain.Entities.Department
                {
                    Id = dept006,
                    Name = "Engineering - Frontend Team",
                    Description = "Frontend development specialists",
                    Code = "ENG-FE",
                    Location = "Seattle Office",
                    CostCenter = "CC-1100",
                    ParentDepartmentId = dept001,  // Sub-department of Engineering
                    IsActive = true
                },
                new HR.Domain.Entities.Department
                {
                    Id = dept007,
                    Name = "Engineering - Backend Team",
                    Description = "Backend and infrastructure development",
                    Code = "ENG-BE",
                    Location = "Seattle Office",
                    CostCenter = "CC-1200",
                    ParentDepartmentId = dept001,  // Sub-department of Engineering
                    IsActive = true
                }
            };

            foreach (var department in departments)
            {
                department.CompanyId = demoCompanyId;
            }

            dbContext.Departments.AddRange(departments);
            await dbContext.SaveChangesAsync();

            // Step 3: Create Employee-Department relationships (many-to-many)
            var employeeDepartments = new[]
            {
                // John - Engineering (primary) + Frontend Team
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp001, DepartmentId = dept001, IsPrimary = true, AllocationPercentage = 70, JoinedDate = DateTime.Now.AddYears(-2) },
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp001, DepartmentId = dept006, IsPrimary = false, AllocationPercentage = 30, JoinedDate = DateTime.Now.AddYears(-1) },

                // Sarah - Sales (primary)
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp002, DepartmentId = dept002, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddYears(-1).AddMonths(-6) },

                // Michael - Marketing (primary) + occasional Engineering collaboration
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp003, DepartmentId = dept003, IsPrimary = true, AllocationPercentage = 90, JoinedDate = DateTime.Now.AddMonths(-6) },
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp003, DepartmentId = dept001, IsPrimary = false, AllocationPercentage = 10, JoinedDate = DateTime.Now.AddMonths(-3) },

                // Emily - HR (primary)
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp004, DepartmentId = dept004, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddYears(-3) },

                // David - Finance (primary)
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp005, DepartmentId = dept005, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddMonths(-9) },

                // Lisa - Engineering (primary)
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp006, DepartmentId = dept001, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddYears(-4) },

                // Robert - Sales (primary)
                new HR.Domain.Entities.EmployeeDepartment { EmployeeId = emp007, DepartmentId = dept002, IsPrimary = true, AllocationPercentage = 100, JoinedDate = DateTime.Now.AddMonths(-3) }
            };

            dbContext.EmployeeDepartments.AddRange(employeeDepartments);
            await dbContext.SaveChangesAsync();

            // Step 4: Create Department-Manager relationships (many-to-many)
            var departmentManagers = new[]
            {
                // Engineering has Lisa as primary manager + John as team lead
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept001, ManagerId = emp006, ManagerRole = "Engineering Manager", IsPrimary = true, StartDate = DateTime.Now.AddYears(-4) },
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept001, ManagerId = emp001, ManagerRole = "Tech Lead", IsPrimary = false, StartDate = DateTime.Now.AddYears(-1) },

                // Sales has Sarah as primary manager
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept002, ManagerId = emp002, ManagerRole = "Sales Manager", IsPrimary = true, StartDate = DateTime.Now.AddYears(-1).AddMonths(-6) },

                // Marketing has Michael as director
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept003, ManagerId = emp003, ManagerRole = "Marketing Director", IsPrimary = true, StartDate = DateTime.Now.AddMonths(-6) },

                // HR has Emily
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept004, ManagerId = emp004, ManagerRole = "HR Manager", IsPrimary = true, StartDate = DateTime.Now.AddYears(-3) },

                // Finance has David
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept005, ManagerId = emp005, ManagerRole = "Finance Manager", IsPrimary = true, StartDate = DateTime.Now.AddMonths(-9) },

                // Frontend Team has John as lead
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept006, ManagerId = emp001, ManagerRole = "Frontend Team Lead", IsPrimary = true, StartDate = DateTime.Now.AddYears(-1) },

                // Backend Team has Lisa overseeing
                new HR.Domain.Entities.DepartmentManager { DepartmentId = dept007, ManagerId = emp006, ManagerRole = "Backend Team Supervisor", IsPrimary = true, StartDate = DateTime.Now.AddYears(-2) }
            };

            dbContext.DepartmentManagers.AddRange(departmentManagers);
            await dbContext.SaveChangesAsync();

            // Step 5: Seed Applicants (Recruiting)
            var applicants = new[]
            {
                new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Alex Johnson", Email = "alex.johnson@example.com", Position = "Software Engineer", Status = HR.Domain.Entities.ApplicantStatus.Interview, AppliedDate = DateTime.Now.AddDays(-10), Experience = "3 years", Phone = "555-0201", Resume = "alex_johnson_resume.pdf" },
                new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Maria Garcia", Email = "maria.garcia@example.com", Position = "Product Manager", Status = HR.Domain.Entities.ApplicantStatus.Screening, AppliedDate = DateTime.Now.AddDays(-6), Experience = "5 years", Phone = "555-0202", Resume = "maria_garcia_resume.pdf" },
                new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "James Lee", Email = "james.lee@example.com", Position = "UX Designer", Status = HR.Domain.Entities.ApplicantStatus.Applied, AppliedDate = DateTime.Now.AddDays(-2), Experience = "2 years", Phone = "555-0203", Resume = "james_lee_resume.pdf" },
                new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Priya Patel", Email = "priya.patel@example.com", Position = "Data Analyst", Status = HR.Domain.Entities.ApplicantStatus.Offer, AppliedDate = DateTime.Now.AddDays(-20), Experience = "4 years", Phone = "555-0204", Resume = "priya_patel_resume.pdf" },
                new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Chris Anderson", Email = "chris.anderson@example.com", Position = "QA Engineer", Status = HR.Domain.Entities.ApplicantStatus.Hired, AppliedDate = DateTime.Now.AddDays(-30), Experience = "6 years", Phone = "555-0205", Resume = "chris_anderson_resume.pdf" },
                new HR.Domain.Entities.Applicant { Id = Guid.NewGuid(), Name = "Sofia Rossi", Email = "sofia.rossi@example.com", Position = "Software Engineer", Status = HR.Domain.Entities.ApplicantStatus.Rejected, AppliedDate = DateTime.Now.AddDays(-15), Experience = "1 year", Phone = "555-0206", Resume = "sofia_rossi_resume.pdf" }
            };
            foreach (var applicant in applicants)
            {
                applicant.CompanyId = demoCompanyId;
            }
            dbContext.Applicants.AddRange(applicants);
            await dbContext.SaveChangesAsync();

            // Step 6: Seed Performance Reviews
            var performanceReviews = new[]
            {
                new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp001, ReviewerName = "Lisa Anderson", ReviewCycle = "2025 Annual", DueDate = DateTime.Now.AddDays(15), Status = HR.Domain.Entities.PerformanceReviewStatus.InProgress, Notes = "On track" },
                new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp002, ReviewerName = "Sarah Johnson", ReviewCycle = "2025 Annual", DueDate = DateTime.Now.AddDays(-5), Status = HR.Domain.Entities.PerformanceReviewStatus.Overdue, Notes = "Needs scheduling" },
                new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp003, ReviewerName = "Michael Williams", ReviewCycle = "2025 Mid-Year", DueDate = DateTime.Now.AddDays(30), Status = HR.Domain.Entities.PerformanceReviewStatus.NotStarted, Notes = string.Empty },
                new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp004, ReviewerName = "Emily Davis", ReviewCycle = "2024 Annual", DueDate = DateTime.Now.AddDays(-60), CompletedDate = DateTime.Now.AddDays(-55), Status = HR.Domain.Entities.PerformanceReviewStatus.Completed, OverallRating = 4, Notes = "Strong performance" },
                new HR.Domain.Entities.PerformanceReview { Id = Guid.NewGuid(), EmployeeId = emp006, ReviewerName = "Lisa Anderson", ReviewCycle = "2025 Annual", DueDate = DateTime.Now.AddDays(45), Status = HR.Domain.Entities.PerformanceReviewStatus.NotStarted, Notes = string.Empty }
            };
            foreach (var review in performanceReviews)
            {
                review.CompanyId = demoCompanyId;
            }
            dbContext.PerformanceReviews.AddRange(performanceReviews);
            await dbContext.SaveChangesAsync();

            // Step 7: Seed Courses (Training)
            var courses = new[]
            {
                new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Leadership Fundamentals", Category = "Leadership", Instructor = "Jane Cooper", Duration = "4 weeks", Format = "Online", EnrolledCount = 24, Capacity = 30, CompletionRate = 78, Status = HR.Domain.Entities.CourseStatus.Active, Description = "Core leadership skills for new managers." },
                new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Advanced C# Programming", Category = "Technical", Instructor = "Robert Fox", Duration = "6 weeks", Format = "Hybrid", EnrolledCount = 18, Capacity = 20, CompletionRate = 92, Status = HR.Domain.Entities.CourseStatus.Active, Description = "Deep dive into modern C# features." },
                new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Workplace Safety", Category = "Compliance", Instructor = "Wade Warren", Duration = "1 week", Format = "In-person", EnrolledCount = 45, Capacity = 50, CompletionRate = 100, Status = HR.Domain.Entities.CourseStatus.Completed, Description = "Mandatory safety training." },
                new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Diversity & Inclusion", Category = "Culture", Instructor = "Esther Howard", Duration = "2 weeks", Format = "Online", EnrolledCount = 12, Capacity = 40, CompletionRate = 40, Status = HR.Domain.Entities.CourseStatus.Upcoming, Description = "Building an inclusive workplace culture." },
                new HR.Domain.Entities.Course { Id = Guid.NewGuid(), Title = "Sales Negotiation Tactics", Category = "Sales", Instructor = "Cameron Williamson", Duration = "3 weeks", Format = "Online", EnrolledCount = 15, Capacity = 25, CompletionRate = 60, Status = HR.Domain.Entities.CourseStatus.Active, Description = "Techniques for closing complex deals." }
            };
            foreach (var course in courses)
            {
                course.CompanyId = demoCompanyId;
            }
            dbContext.Courses.AddRange(courses);
            await dbContext.SaveChangesAsync();

            // Step 8: Seed Compensation Records
            var compensationRecords = new[]
            {
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp001, AnnualSalary = 95000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddYears(-2), IsCurrent = false },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp001, AnnualSalary = 102000, ChangeType = HR.Domain.Entities.CompensationChangeType.MeritIncrease, Reason = "Annual review", EffectiveDate = DateTime.Now.AddYears(-1), IsCurrent = true },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp002, AnnualSalary = 78000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddYears(-1).AddMonths(-6), IsCurrent = true },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp003, AnnualSalary = 88000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddMonths(-6), IsCurrent = true },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp004, AnnualSalary = 85000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddYears(-3), IsCurrent = false },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp004, AnnualSalary = 92000, ChangeType = HR.Domain.Entities.CompensationChangeType.Promotion, Reason = "Promoted to HR Manager", EffectiveDate = DateTime.Now.AddYears(-1), IsCurrent = true },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp005, AnnualSalary = 91000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddMonths(-9), IsCurrent = true },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp006, AnnualSalary = 118000, ChangeType = HR.Domain.Entities.CompensationChangeType.MarketAdjustment, Reason = "Market rate adjustment", EffectiveDate = DateTime.Now.AddMonths(-4), IsCurrent = true },
                new HR.Domain.Entities.CompensationRecord { Id = Guid.NewGuid(), EmployeeId = emp007, AnnualSalary = 72000, ChangeType = HR.Domain.Entities.CompensationChangeType.Hire, EffectiveDate = DateTime.Now.AddMonths(-3), IsCurrent = true }
            };
            foreach (var record in compensationRecords)
            {
                record.CompanyId = demoCompanyId;
            }
            dbContext.CompensationRecords.AddRange(compensationRecords);
            await dbContext.SaveChangesAsync();

            // Step 9: Seed Time Off Requests
            var timeOffRequests = new[]
            {
                new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp001, Type = HR.Domain.Entities.TimeOffType.Vacation, StartDate = DateTime.Now.AddDays(10), EndDate = DateTime.Now.AddDays(14), Hours = 32, Status = HR.Domain.Entities.TimeOffStatus.Approved, RequestedDate = DateTime.Now.AddDays(-5), DecisionDate = DateTime.Now.AddDays(-4), AnnualBalanceHours = 120 },
                new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp002, Type = HR.Domain.Entities.TimeOffType.Sick, StartDate = DateTime.Now.AddDays(-2), EndDate = DateTime.Now.AddDays(-1), Hours = 16, Status = HR.Domain.Entities.TimeOffStatus.Approved, RequestedDate = DateTime.Now.AddDays(-3), DecisionDate = DateTime.Now.AddDays(-3), AnnualBalanceHours = 64 },
                new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp003, Type = HR.Domain.Entities.TimeOffType.Vacation, StartDate = DateTime.Now.AddDays(20), EndDate = DateTime.Now.AddDays(25), Hours = 40, Status = HR.Domain.Entities.TimeOffStatus.Pending, RequestedDate = DateTime.Now.AddDays(-1), AnnualBalanceHours = 96 },
                new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp004, Type = HR.Domain.Entities.TimeOffType.Personal, StartDate = DateTime.Now.AddDays(3), EndDate = DateTime.Now.AddDays(3), Hours = 8, Status = HR.Domain.Entities.TimeOffStatus.Pending, RequestedDate = DateTime.Now, AnnualBalanceHours = 80 },
                new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp006, Type = HR.Domain.Entities.TimeOffType.Vacation, StartDate = DateTime.Now.AddDays(-15), EndDate = DateTime.Now.AddDays(-10), Hours = 40, Status = HR.Domain.Entities.TimeOffStatus.Approved, RequestedDate = DateTime.Now.AddDays(-20), DecisionDate = DateTime.Now.AddDays(-19), AnnualBalanceHours = 104 },
                new HR.Domain.Entities.TimeOffRequest { Id = Guid.NewGuid(), EmployeeId = emp007, Type = HR.Domain.Entities.TimeOffType.Unpaid, StartDate = DateTime.Now.AddDays(30), EndDate = DateTime.Now.AddDays(32), Hours = 24, Status = HR.Domain.Entities.TimeOffStatus.Denied, RequestedDate = DateTime.Now.AddDays(-2), DecisionDate = DateTime.Now.AddDays(-1), AnnualBalanceHours = 40 }
            };
            foreach (var request in timeOffRequests)
            {
                request.CompanyId = demoCompanyId;
            }
            dbContext.TimeOffRequests.AddRange(timeOffRequests);
            await dbContext.SaveChangesAsync();

            // Step 10: Seed Employee Demographics (aggregate-only reporting data)
            var demographics = new[]
            {
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp001, Gender = "Male", EthnicityGroup = "White", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = false, HasDisability = false },
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp002, Gender = "Female", EthnicityGroup = "Hispanic or Latino", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = false },
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp003, Gender = "Male", EthnicityGroup = "Asian", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = true, HasDisability = false },
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp004, Gender = "Female", EthnicityGroup = "Black or African American", AgeRangeMin = 45, AgeRangeMax = 54, IsVeteran = false, HasDisability = false },
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp005, Gender = "Male", EthnicityGroup = "White", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = true },
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp006, Gender = "Female", EthnicityGroup = "Asian", AgeRangeMin = 35, AgeRangeMax = 44, IsVeteran = false, HasDisability = false },
                new HR.Domain.Entities.EmployeeDemographics { Id = Guid.NewGuid(), EmployeeId = emp007, Gender = "Non-binary", EthnicityGroup = "White", AgeRangeMin = 25, AgeRangeMax = 34, IsVeteran = false, HasDisability = false }
            };
            foreach (var demo in demographics)
            {
                demo.CompanyId = demoCompanyId;
            }
            dbContext.EmployeeDemographics.AddRange(demographics);
            await dbContext.SaveChangesAsync();

            Console.WriteLine("✓ Seeded comprehensive HR data:");
            Console.WriteLine("  - 7 employees with full details");
            Console.WriteLine("  - 7 departments (5 main + 2 sub-departments/pods)");
            Console.WriteLine("  - Multiple managers per department");
            Console.WriteLine("  - Employees in multiple departments");
            Console.WriteLine("  - Department hierarchy (Engineering with Frontend/Backend teams)");
            Console.WriteLine("  - 6 recruiting applicants");
            Console.WriteLine("  - 5 performance reviews");
            Console.WriteLine("  - 5 training courses");
            Console.WriteLine("  - 8 compensation records");
            Console.WriteLine("  - 6 time off requests");
            Console.WriteLine("  - 7 employee demographics records");
        }
#pragma warning restore CS0618

        /// <summary>
        /// Applies pending EF Core migrations for a module's SQLite DbContext, tolerating
        /// missing/unavailable databases gracefully so shell startup is not blocked.
        /// </summary>
        internal static async Task MigrateModuleDatabaseAsync<TContext>(IServiceProvider services, string moduleName)
            where TContext : Microsoft.EntityFrameworkCore.DbContext
        {
            try
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<TContext>();

                if (context.Database.IsRelational())
                {
                    Console.WriteLine($"Applying {moduleName} database migrations...");
                    await context.Database.MigrateAsync();
                    Console.WriteLine($"✓ {moduleName} database migrations applied");
                }
                else
                {
                    await context.Database.EnsureCreatedAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Warning: {moduleName} database initialization failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Initialize LMS database (run migrations) in all environments
        /// </summary>
        internal static async Task InitializeLMSDatabaseAsync(IServiceProvider services)
        {
            try
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LMS.Infrastructure.Persistence.LMSDbContext>();

                if (context.Database.IsRelational())
                {
                    Console.WriteLine("Applying LMS database migrations...");
                    await context.Database.MigrateAsync();
                    Console.WriteLine("✓ LMS database migrations applied");
                }
                else
                {
                    Console.WriteLine("✓ In-memory database ready for LMS");
                    await context.Database.EnsureCreatedAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Warning: LMS database initialization failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Seeds the LMS database with demo courses and content
        /// </summary>
        internal static async Task SeedLMSDataAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LMS.Infrastructure.Persistence.LMSDbContext>();
            var seedData = scope.ServiceProvider.GetRequiredService<LMS.Infrastructure.Data.LMSSeedData>();

            try
            {
                // Seed the data (database already initialized by InitializeLMSDatabaseAsync)
                await seedData.SeedAsync();
                Console.WriteLine("✓ Seeded LMS data successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error seeding LMS data: {ex.Message}");
            }
        }

        /// <summary>
        /// Seeds sample Inventory data (warehouse, supplier, products, stock) in development.
        /// </summary>
        internal static async Task SeedInventoryDataAsync(IServiceProvider services)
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

        /// <summary>
        /// Seeds sample Sales data (quotes and orders) in development.
        /// </summary>
        internal static async Task SeedSalesDataAsync(IServiceProvider services)        {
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

        /// <summary>
        /// Seeds sample Services (catalog) data in development.
        /// </summary>
        internal static async Task SeedServicesDataAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<global::Services.Infrastructure.Data.ServicesDbContext>();

            if (await dbContext.Services.AnyAsync())
            {
                return; // Skip seeding if data exists
            }

            var demoCompanyId = BusinessAsUsual.Infrastructure.SeedData.DemoTenant.CompanyId;
            var now = DateTime.UtcNow;

            var seedServices = new List<global::Services.Domain.Entities.Service>
            {
                new() { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Standard Consultation", Description = "A standard 30-minute consultation.", BasePrice = 49.99M, IsActive = true, CreatedAt = now },
                new() { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "Premium Consultation", Description = "A 60-minute deep-dive session.", BasePrice = 99.99M, IsActive = true, CreatedAt = now },
                new() { Id = Guid.NewGuid(), CompanyId = demoCompanyId, Name = "On-site Visit", Description = "Travel to customer site for assessment.", BasePrice = 199.99M, IsActive = true, CreatedAt = now }
            };

            dbContext.Services.AddRange(seedServices);
            await dbContext.SaveChangesAsync();
            Console.WriteLine("✓ Seeded Services data: 3 catalog services");
        }

        /// <summary>
        /// Seeds sample CRM data (leads, customers, opportunities, activities, email templates)
        /// in development. Reuses CRM.Infrastructure.Persistence.CrmSeeder so the shell and
        /// CRM.API stay in sync.
        /// </summary>
        internal static async Task SeedCRMDataAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CRM.Infrastructure.Persistence.CrmDbContext>();
            await new CRM.Infrastructure.Persistence.CrmSeeder(dbContext).SeedAsync();
        }
    }
}
