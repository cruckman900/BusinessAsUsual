using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Application.Services;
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

// Event bus (in-process by default, or a real broker when EventBus:Provider=Broker)
// + HR timekeeping. Time-clock punches are recorded into an in-memory (EF-ready)
// store and published as integration events; on an end-of-day punch HR closes the
// timesheet and publishes TimesheetSubmitted so Finance can hold it as pending
// payroll. HR also consumes CourseCompletedEvent from LMS to track employee training.
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddHandler<HR.Application.EventHandlers.CourseCompletedEvent, HR.Application.EventHandlers.CourseCompletedEventHandler>();
});
builder.Services.AddSingleton<TimekeepingDataStore>();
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

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "HR Service API v1"));
    // HTTPS redirection only in dev; in Production the ALB terminates TLS and forwards HTTP.
    app.UseHttpsRedirection();
}

app.UseCors("AllowAll");

// Tenant resolution middleware - must come before authorization/controllers
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymousTenant();

// Dev/demo-only endpoint that clears and reseeds the HR database so a fresh, fully
// populated "tenant" dataset (departments/employees) is available on demand. Mirrors
// the Sales/Inventory tenant-reset endpoints.
app.MapPost("/api/hr/tenant-reset", async (HRDbContext context) =>
{
    context.TrainingCompletions.RemoveRange(context.TrainingCompletions);
    context.DepartmentManagers.RemoveRange(context.DepartmentManagers);
    context.EmployeeDepartments.RemoveRange(context.EmployeeDepartments);
    context.Applicants.RemoveRange(context.Applicants);
    context.PerformanceReviews.RemoveRange(context.PerformanceReviews);
    context.Courses.RemoveRange(context.Courses);
    context.CompensationRecords.RemoveRange(context.CompensationRecords);
    context.TimeOffRequests.RemoveRange(context.TimeOffRequests);
    context.EmployeeDemographics.RemoveRange(context.EmployeeDemographics);
    context.Employees.RemoveRange(context.Employees);
    context.Departments.RemoveRange(context.Departments);
    await context.SaveChangesAsync();

    await new HRSeeder(context).SeedAsync();

    return Results.Ok(new { message = "HR tenant database reset and reseeded." });
}).AllowAnonymousTenant();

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
