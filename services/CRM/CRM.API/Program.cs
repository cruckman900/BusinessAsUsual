using CRM.Application.Services;
using CRM.Infrastructure.Persistence;
using CRM.Infrastructure.Services;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure;
using BusinessAsUsual.Infrastructure.Extensions;
using BusinessAsUsual.Infrastructure.Middleware;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using CRM.Application.Events;
using Microsoft.EntityFrameworkCore;

// Load environment variables (.env.local/.env.ci or AWS Secrets Manager in Production) so
// secrets such as JWT_SIGNING_KEY are populated before configuration/services are built.
await ConfigLoader.LoadEnvironmentVariables();

var builder = WebApplication.CreateBuilder(args);
// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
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
builder.Services.AddScoped<CRM.Application.Interfaces.IActivityService, EfActivityService>();
builder.Services.AddScoped<CRM.Application.Interfaces.IEmailTemplateService, EfEmailTemplateService>();
builder.Services.AddScoped<ILeadScoringService, LeadScoringService>();

// Register HTTP client for module registration
builder.Services.AddHttpClient<IModuleRegistrationService, ModuleRegistrationService>();

// Event bus (in-process by default, or a real broker when EventBus:Provider=Broker)
// so CRM can publish integration events (e.g. OpportunityWon) and consume Sales
// events (e.g. OrderCreated) to track customer activity.
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddHandler<OrderCreatedIntegrationEvent, OrderCreatedEventHandler>();
});

// Keep the module registered (retry on startup + heartbeat to survive registry restarts)
builder.Services.AddHostedService<CRM.API.Services.ModuleRegistrationHostedService>();

// Health checks
var healthChecks = builder.Services.AddHealthChecks();
healthChecks.AddDbContextCheck<CrmDbContext>();

// JWT bearer authentication - validates tokens issued by Platform.Application's AuthService.
builder.Services.AddSharedJwtAuthentication(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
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

// Dev/demo-only endpoint that clears and reseeds the CRM database so a fresh, fully
// populated "tenant" dataset (leads/opportunities/customers/activities/templates) is
// available on demand. Mirrors the Finance/HR/Sales/Inventory tenant-reset endpoints.
app.MapPost("/api/crm/tenant-reset", async (CrmDbContext context) =>
{
    context.Activities.RemoveRange(context.Activities);
    context.Notes.RemoveRange(context.Notes);
    context.EmailTemplates.RemoveRange(context.EmailTemplates);
    context.Opportunities.RemoveRange(context.Opportunities);
    context.Leads.RemoveRange(context.Leads);
    context.Customers.RemoveRange(context.Customers);
    await context.SaveChangesAsync();

    await new CrmSeeder(context).SeedAsync();

    return Results.Ok(new { message = "CRM tenant database reset and reseeded." });
}).AllowAnonymousTenant().AllowAnonymous();

// Initialize database on startup. Runs in all environments so the active database
// (SQLite demo or SQL Server production) is created/migrated on first deploy.
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();

        if (db.Database.IsRelational())
        {
            Console.WriteLine("Applying CRM database migrations...");
            db.Database.Migrate();
            Console.WriteLine("✓ CRM database migrations applied");
        }
        else
        {
            Console.WriteLine("✓ In-memory database ready for CRM Service");
            db.Database.EnsureCreated();
        }

        await new CrmSeeder(db).SeedAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️  Warning: CRM database initialization failed: {ex.Message}");
    }
}

app.Run();

// Exposed so WebApplicationFactory<Program> can bootstrap the API in functional tests.
public partial class Program { }

