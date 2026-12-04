using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.Extensions;
using BusinessAsUsual.Infrastructure.Middleware;
using HR.API.Seeding;
using HR.Application.Services;
using HR.Domain.Repositories;
using HR.Infrastructure;
using HR.Infrastructure.Persistence;
using HR.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

// Load environment variables from .env file
await ConfigLoader.LoadEnvironmentVariables();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "HR Service API", Version = "v1" });
});

// Database configuration - SQLite for demo persistence (default), SQL Server for production.
// HR_SQL_CONNECTION_STRING (if set) supplies the production SQL Server connection string.
var hrSqlServerConnectionString = ConfigLoader.Get("HR_SQL_CONNECTION_STRING");
builder.Services.AddHRDbContext(builder.Configuration, hrSqlServerConnectionString);

// Register repositories
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();

// Register tenant context (scoped per request)
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register services
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

// Event bus (in-process by default, or a real broker when EventBus:Provider=Broker,
// which this service uses via RabbitMQ/MassTransit) + HR timekeeping. Time-clock
// punches are persisted directly to HRDbContext (Timesheets/TimeEntries) by the
// instance that receives the HTTP punch; all HR.API instances share a single
// HRDbContext database (SQLite demo file or SQL Server), so that direct write is
// already the single source of truth. TimeClockPunchedIntegrationEvent is still
// published for any other consumers, but TimeClockPunchedProjectionHandler is a
// no-op here - it used to redundantly re-write the same punch into the same
// database, racing the original request and causing
// DbUpdateConcurrencyException. On an end-of-day punch HR closes the timesheet
// and publishes TimesheetSubmitted so Finance can hold it as pending payroll. HR
// also consumes TrainingCompletedIntegrationEvent from LMS to track employee
// training.
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddHandler<TrainingCompletedIntegrationEvent, HR.Application.EventHandlers.CourseCompletedEventHandler>();
    bus.AddHandler<TimeClockPunchedIntegrationEvent, HR.Application.EventHandlers.TimeClockPunchedProjectionHandler>();
});
builder.Services.AddScoped<ITimekeepingService, TimekeepingService>();

// Register HTTP client for module registration
builder.Services.AddHttpClient<IModuleRegistrationService, ModuleRegistrationService>();

// Keep the module registered (retry on startup + heartbeat to survive registry restarts)
builder.Services.AddHostedService<HR.API.Services.ModuleRegistrationHostedService>();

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
healthChecks.AddDbContextCheck<HRDbContext>();

// JWT bearer authentication - validates tokens issued by Platform.Application's AuthService.
// Shared Jwt:Issuer/Audience/Key configuration must match across every service API.
builder.Services.AddSharedJwtAuthentication(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "HR Service API v1"));
}

app.UseCors("AllowAll");

// Authentication must run before tenant resolution so context.User claims (CompanyId,
// TenantDb) are populated for TenantResolutionMiddleware to read.
app.UseAuthentication();

// Tenant resolution middleware - must come before authorization/controllers
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymousTenant().AllowAnonymous();

// Note: the /api/hr/tenant-reset dev/demo endpoint is implemented by
// TenantResetController, not as a minimal API here. A duplicate MapPost of the same
// route previously caused Swashbuckle to throw "Conflicting method/path combination"
// when generating swagger.json, surfacing as a 500 "Failed to load API definition"
// error on the Swagger UI page.

// Initialize database on startup. Runs in all environments so the active database
// (SQLite demo or SQL Server production) is created/migrated on first deploy.
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HRDbContext>();

        if (db.Database.IsRelational())
        {
            Console.WriteLine("Applying HR database migrations...");
            db.Database.Migrate();
            Console.WriteLine("✓ HR database migrations applied");
        }
        else
        {
            Console.WriteLine("✓ In-memory database ready for HR Service");
            db.Database.EnsureCreated();
        }

        await new HRSeeder(db).SeedAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️  Warning: HR database initialization failed: {ex.Message}");
    }
}

// Module registration is handled by ModuleRegistrationHostedService
// (retries on startup and re-registers periodically so the module survives a registry restart).

app.Run();

// Exposed so WebApplicationFactory<Program> can bootstrap the API in functional tests.
public partial class Program { }
