using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.Application.Interfaces;
using Platform.Application.Services;
using Platform.Domain.Interfaces;
using Platform.Infrastructure.Data;
using Platform.Infrastructure.Repositories;
using Platform.Infrastructure.Services;
using BusinessAsUsual.Application.Services;

namespace Platform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext (SQLite demo / SQL Server production, selected via "UseDemoDatabase")
        services.AddPlatformDbContext(configuration);

        // Register tenant context. Uses TryAdd so that a host which has already registered its
        // own ITenantContext/ITenantContextAccessor (e.g. the Blazor shell, which pre-seeds a
        // default tenant so prerendered pages have a resolved tenant before any circuit exists)
        // is not silently clobbered by this module's own unconfigured registration - the last
        // registration for a service type wins, so registering unconditionally here would cause
        // ITenantContext.CompanyId to throw "Tenant context has not been resolved" even when the
        // host's own tenant context was already correctly set up.
        services.TryAddScoped<ITenantContext, TenantContext>();
        services.TryAddSingleton<ITenantContextAccessor, TenantContextAccessor>();

        // Register repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IUserPermissionRepository, UserPermissionRepository>();

        // Register import services
        services.AddScoped<ISchemaIntrospectionService, SchemaIntrospectionService>();
        services.AddScoped<IFileParserService, FileParserService>();
        services.AddScoped<IDataTransformationService, DataTransformationService>();
        services.AddScoped<IColumnMappingService, ColumnMappingService>();
        services.AddScoped<IBatchImportService, BatchImportService>();
        services.AddScoped<IMappingTemplateService, MappingTemplateService>();

        // Register Reporting/Integrations/Localization services (real, EF-backed; auto-seed
        // realistic sample data for the built-in demo/test company only - see each service's
        // SeedDemoDataIfNeededAsync/SeedCatalogIfNeededAsync/SeedDefaultsIfNeededAsync).
        services.AddScoped<IReportingService, ReportingService>();
        services.AddScoped<IIntegrationService, IntegrationService>();
        services.AddScoped<ILocalizationService, LocalizationService>();

        return services;
    }
}
