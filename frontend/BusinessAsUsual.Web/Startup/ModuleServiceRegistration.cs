using HR.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Platform.Infrastructure;

namespace BusinessAsUsual.Web.Startup
{
    /// <summary>
    /// Registers per-module (HR, CRM, Services, Platform, Sales, Inventory, Mining) application
    /// services needed for embedded module components rendered inside the shell. Extracted from
    /// <see cref="Program"/> to keep the composition root focused on top-level wiring.
    /// </summary>
    internal static class ModuleServiceRegistration
    {
        /// <summary>
        /// Registers HR module services needed for embedded HR.Web components.
        /// </summary>
        public static void RegisterHRModuleServices(IServiceCollection services, IConfiguration configuration)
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
                    sp.GetRequiredService<BusinessAsUsual.Application.Services.ITenantContextAccessor>(),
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
        public static void RegisterCRMModuleServices(IServiceCollection services, IConfiguration configuration)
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
        public static void RegisterServicesModuleServices(IServiceCollection services, IConfiguration configuration)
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
        public static void RegisterPlatformModuleServices(IServiceCollection services, IConfiguration configuration)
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
        public static void RegisterSalesModuleServices(IServiceCollection services, IConfiguration configuration)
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
        public static void RegisterInventoryModuleServices(IServiceCollection services, IConfiguration configuration)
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
        /// Registers Mining module services for embedded Mining.Web components.
        /// Uses real repository-backed services so seeded extraction sites/equipment/etc. surface in the shell.
        /// </summary>
        public static void RegisterMiningModuleServices(IServiceCollection services, IConfiguration configuration)
        {
            // Database configuration - SQLite for demo persistence (default), SQL Server for production
            Mining.Infrastructure.Persistence.MiningDbContextRegistration.AddMiningDbContext(services, configuration);

            services.AddScoped<Mining.Domain.Repositories.IExtractionSiteRepository, Mining.Infrastructure.Repositories.ExtractionSiteRepository>();
            services.AddScoped<Mining.Domain.Repositories.IMaterialExtractionRepository, Mining.Infrastructure.Repositories.MaterialExtractionRepository>();
            services.AddScoped<Mining.Domain.Repositories.IEquipmentRepository, Mining.Infrastructure.Repositories.EquipmentRepository>();
            services.AddScoped<Mining.Domain.Repositories.ISafetyIncidentRepository, Mining.Infrastructure.Repositories.SafetyIncidentRepository>();
            services.AddScoped<Mining.Domain.Repositories.IEnvironmentalReadingRepository, Mining.Infrastructure.Repositories.EnvironmentalReadingRepository>();
            services.AddScoped<Mining.Domain.Repositories.IPermitRepository, Mining.Infrastructure.Repositories.PermitRepository>();
            services.AddScoped<Mining.Domain.Repositories.IMiningAuditLogRepository, Mining.Infrastructure.Repositories.MiningAuditLogRepository>();
            services.AddScoped<Mining.Domain.Repositories.IMaintenanceWorkOrderRepository, Mining.Infrastructure.Repositories.MaintenanceWorkOrderRepository>();
            services.AddScoped<Mining.Domain.Repositories.IInspectionRecordRepository, Mining.Infrastructure.Repositories.InspectionRecordRepository>();
            services.AddScoped<Mining.Domain.Repositories.IDowntimeEventRepository, Mining.Infrastructure.Repositories.DowntimeEventRepository>();
            services.AddScoped<Mining.Domain.Repositories.IEquipmentUtilizationRepository, Mining.Infrastructure.Repositories.EquipmentUtilizationRepository>();
            services.AddScoped<Mining.Domain.Repositories.IProductionTargetRepository, Mining.Infrastructure.Repositories.ProductionTargetRepository>();
            services.AddScoped<Mining.Domain.Repositories.IShiftProductionLogRepository, Mining.Infrastructure.Repositories.ShiftProductionLogRepository>();

            services.AddScoped<Mining.Application.Services.IExtractionSiteService, Mining.Application.Services.ExtractionSiteService>();
            services.AddScoped<Mining.Application.Services.IMaterialExtractionService, Mining.Application.Services.MaterialExtractionService>();
            services.AddScoped<Mining.Application.Services.IEquipmentService, Mining.Application.Services.EquipmentService>();
            services.AddScoped<Mining.Application.Services.ISafetyIncidentService, Mining.Application.Services.SafetyIncidentService>();
            services.AddScoped<Mining.Application.Services.IEnvironmentalReadingService, Mining.Application.Services.EnvironmentalReadingService>();
            services.AddScoped<Mining.Application.Services.IPermitService, Mining.Application.Services.PermitService>();
            services.AddScoped<Mining.Application.Services.IMiningAuditLogService, Mining.Application.Services.MiningAuditLogService>();
            services.AddScoped<Mining.Application.Services.IRegulatoryReportService, Mining.Application.Services.RegulatoryReportService>();
            services.AddScoped<Mining.Application.Services.IMaintenanceWorkOrderService, Mining.Application.Services.MaintenanceWorkOrderService>();
            services.AddScoped<Mining.Application.Services.IInspectionRecordService, Mining.Application.Services.InspectionRecordService>();
            services.AddScoped<Mining.Application.Services.IDowntimeEventService, Mining.Application.Services.DowntimeEventService>();
            services.AddScoped<Mining.Application.Services.IEquipmentUtilizationService, Mining.Application.Services.EquipmentUtilizationService>();
            services.AddScoped<Mining.Application.Services.IProductionTargetService, Mining.Application.Services.ProductionTargetService>();
            services.AddScoped<Mining.Application.Services.IShiftProductionLogService, Mining.Application.Services.ShiftProductionLogService>();
        }
    }
}
