using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure;
using BusinessAsUsual.Infrastructure.Extensions;
using BusinessAsUsual.Infrastructure.Middleware;
using Mining.API.Seeding;
using Mining.Application.Services;
using Mining.Domain.Repositories;
using Mining.Infrastructure;
using Mining.Infrastructure.Persistence;
using Mining.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

// Load environment variables from .env file
await ConfigLoader.LoadEnvironmentVariables();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Mining Service API", Version = "v1" });
});

// Database configuration - SQLite for demo persistence (default), SQL Server for production.
var miningSqlServerConnectionString = ConfigLoader.Get("MINING_SQL_CONNECTION_STRING");
builder.Services.AddMiningDbContext(builder.Configuration, miningSqlServerConnectionString);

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

// Register tenant context (scoped per request)
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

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
// Mining is a publisher only in this release: MaterialReadyForTransportIntegrationEvent
// and SafetyIncidentReportedIntegrationEvent are consumed by Logistics. No handlers are
// registered here because Mining does not currently consume any integration events.
builder.Services.AddEventBus(builder.Configuration, bus => { });

// Register HTTP client for module registration
builder.Services.AddHttpClient<IModuleRegistrationService, ModuleRegistrationService>();

// Keep the module registered (retry on startup + heartbeat to survive registry restarts)
builder.Services.AddHostedService<Mining.API.Services.ModuleRegistrationHostedService>();

// CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health checks
var healthChecks = builder.Services.AddHealthChecks();
healthChecks.AddDbContextCheck<MiningDbContext>();

// JWT bearer authentication - shared configuration across every service API.
builder.Services.AddSharedJwtAuthentication(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Mining Service API v1"));
}

app.UseCors("AllowAll");

app.UseAuthentication();

// Tenant resolution middleware - must come before authorization/controllers
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymousTenant().AllowAnonymous();

// Dev/demo-only endpoint that clears and reseeds the Mining database.
app.MapPost("/api/mining/tenant-reset", async (MiningDbContext context) =>
{
    context.MiningAuditLogEntries.RemoveRange(context.MiningAuditLogEntries);
    context.ShiftProductionLogs.RemoveRange(context.ShiftProductionLogs);
    context.ProductionTargets.RemoveRange(context.ProductionTargets);
    context.EquipmentUtilizationReadings.RemoveRange(context.EquipmentUtilizationReadings);
    context.DowntimeEvents.RemoveRange(context.DowntimeEvents);
    context.InspectionRecords.RemoveRange(context.InspectionRecords);
    context.MaintenancePartUsages.RemoveRange(context.MaintenancePartUsages);
    context.MaintenanceWorkOrders.RemoveRange(context.MaintenanceWorkOrders);
    context.EnvironmentalReadings.RemoveRange(context.EnvironmentalReadings);
    context.Permits.RemoveRange(context.Permits);
    context.SafetyIncidents.RemoveRange(context.SafetyIncidents);
    context.Equipment.RemoveRange(context.Equipment);
    context.MaterialExtractions.RemoveRange(context.MaterialExtractions);
    context.ExtractionSites.RemoveRange(context.ExtractionSites);
    await context.SaveChangesAsync();

    await new MiningSeeder(context).SeedAsync();

    return Results.Ok(new { message = "Mining tenant database reset and reseeded." });
}).AllowAnonymousTenant().AllowAnonymous();

// Initialize database on startup.
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiningDbContext>();

        if (db.Database.IsRelational())
        {
            Console.WriteLine("Applying Mining database migrations...");
            // No hand-authored EF migrations yet for this initial release; EnsureCreated
            // keeps the demo/dev experience working. Add `dotnet ef migrations add` output
            // under Migrations/Sqlite and Migrations/SqlServer before going to production,
            // then switch this to db.Database.Migrate() (see HR.API/Program.cs).
            db.Database.EnsureCreated();
            Console.WriteLine("✓ Mining database ready");
        }
        else
        {
            Console.WriteLine("✓ In-memory database ready for Mining Service");
            db.Database.EnsureCreated();
        }

        await new MiningSeeder(db).SeedAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️  Warning: Mining database initialization failed: {ex.Message}");
    }
}

app.Run();

// Exposed so WebApplicationFactory<Program> can bootstrap the API in functional tests.
public partial class Program { }
