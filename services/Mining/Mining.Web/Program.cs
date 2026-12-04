using Mining.Web.Components;
using Mining.Application.Services;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Mining.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using MudBlazor.Services;
using ApexCharts;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Shared.UI.Localization;
using Microsoft.Extensions.DependencyInjection.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container - using Blazor Server to match shell
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Localization infrastructure for shared UI components (e.g. BusinessAsUsual.Shared.UI's
// CustomDataGrid). Mining.Web does not yet localize its own pages but must still register
// localization services so the shared component resolves without throwing.
builder.Services.AddLocalization();

// Add MudBlazor services
builder.Services.AddMudServices();
builder.Services.Replace(ServiceDescriptor.Scoped<MudLocalizer, BauMudLocalizer>());

// Add ApexCharts for Production & Yield Analytics charts
builder.Services.AddApexCharts();

// Database configuration - SQLite for demo persistence (default), SQL Server for production
builder.Services.AddMiningDbContext(builder.Configuration);

// Register tenant context for multi-tenant isolation (TenantContextCircuitHandler in the
// shell will populate this per-circuit; standalone runs default to unresolved until set).
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register repositories
builder.Services.AddScoped<IExtractionSiteRepository, ExtractionSiteRepository>();
builder.Services.AddScoped<IMaterialExtractionRepository, MaterialExtractionRepository>();
builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
builder.Services.AddScoped<ISafetyIncidentRepository, SafetyIncidentRepository>();
builder.Services.AddScoped<IEnvironmentalReadingRepository, EnvironmentalReadingRepository>();
builder.Services.AddScoped<IPermitRepository, PermitRepository>();
builder.Services.AddScoped<IMiningAuditLogRepository, MiningAuditLogRepository>();
builder.Services.AddScoped<IMaintenanceWorkOrderRepository, MaintenanceWorkOrderRepository>();
builder.Services.AddScoped<IInspectionRecordRepository, InspectionRecordRepository>();
builder.Services.AddScoped<IDowntimeEventRepository, DowntimeEventRepository>();
builder.Services.AddScoped<IEquipmentUtilizationRepository, EquipmentUtilizationRepository>();
builder.Services.AddScoped<IProductionTargetRepository, ProductionTargetRepository>();
builder.Services.AddScoped<IShiftProductionLogRepository, ShiftProductionLogRepository>();

// Register application services
builder.Services.AddScoped<IExtractionSiteService, ExtractionSiteService>();
builder.Services.AddScoped<IMaterialExtractionService, MaterialExtractionService>();
builder.Services.AddScoped<IEquipmentService, EquipmentService>();
builder.Services.AddScoped<ISafetyIncidentService, SafetyIncidentService>();
builder.Services.AddScoped<IEnvironmentalReadingService, EnvironmentalReadingService>();
builder.Services.AddScoped<IPermitService, PermitService>();
builder.Services.AddScoped<IMiningAuditLogService, MiningAuditLogService>();
builder.Services.AddScoped<IRegulatoryReportService, RegulatoryReportService>();
builder.Services.AddScoped<IMaintenanceWorkOrderService, MaintenanceWorkOrderService>();
builder.Services.AddScoped<IInspectionRecordService, InspectionRecordService>();
builder.Services.AddScoped<IDowntimeEventService, DowntimeEventService>();
builder.Services.AddScoped<IEquipmentUtilizationService, EquipmentUtilizationService>();
builder.Services.AddScoped<IProductionTargetService, ProductionTargetService>();
builder.Services.AddScoped<IShiftProductionLogService, ShiftProductionLogService>();

// Event bus
// Mining.Web calls into the same Application services as Mining.API, so it needs the bus
// registered too in order to satisfy IEventBus dependencies.
builder.Services.AddEventBus(builder.Configuration, bus => { });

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
app.UseCors("AllowWebShell");
app.UseAntiforgery();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
