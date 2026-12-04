using Finance.API.Seeding;
using Finance.Application.Services;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Services;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure;
using BusinessAsUsual.Infrastructure.Extensions;
using BusinessAsUsual.Infrastructure.Middleware;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using Finance.Application.Events;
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
// FINANCE_SQL_CONNECTION_STRING (if set) supplies the production SQL Server connection string.
var financeSqlServerConnectionString = builder.Configuration["FINANCE_SQL_CONNECTION_STRING"]
    ?? Environment.GetEnvironmentVariable("FINANCE_SQL_CONNECTION_STRING");
builder.Services.AddFinanceDbContext(builder.Configuration, financeSqlServerConnectionString);

// Register tenant context (scoped per request)
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();

// Register Finance services (EF-backed, tenant-scoped persistence)
builder.Services.AddScoped<IInvoiceService, EfInvoiceService>();
builder.Services.AddScoped<IPaymentService, EfPaymentService>();
builder.Services.AddScoped<IBillService, EfBillService>();
builder.Services.AddScoped<IVendorPaymentService, EfVendorPaymentService>();
builder.Services.AddScoped<ICollectionService, EfCollectionService>();
builder.Services.AddScoped<IBankingService, EfBankingService>();
builder.Services.AddScoped<IGeneralLedgerService, EfGeneralLedgerService>();
builder.Services.AddScoped<IFinanceReportService, EfFinanceReportService>();
builder.Services.AddScoped<IPayrollService, EfPayrollService>();

// Register HTTP client for module registration
builder.Services.AddHttpClient<IModuleRegistrationService, ModuleRegistrationService>();

// Event bus (in-process by default, or a real broker when EventBus:Provider=Broker)
// + Finance consumers. When CRM publishes OpportunityWon, Finance creates a draft
// invoice; when HR publishes TimesheetSubmitted, Finance holds it as pending payroll.
// When Sales publishes OrderConfirmed, Finance creates an invoice for the order.
// In broker mode these arrive cross-process over RabbitMQ. See the WIP doc for details.
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddHandler<OpportunityWonIntegrationEvent, OpportunityWonHandler>();
    bus.AddHandler<TimesheetSubmittedIntegrationEvent, TimesheetSubmittedHandler>();
    bus.AddHandler<OrderConfirmedIntegrationEvent, OrderConfirmedEventHandler>();
});

// Keep the module registered (retry on startup + heartbeat to survive registry restarts)
builder.Services.AddHostedService<Finance.API.Services.ModuleRegistrationHostedService>();

// Health checks
var healthChecks = builder.Services.AddHealthChecks();
healthChecks.AddDbContextCheck<FinanceDbContext>();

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

// Dev/demo-only endpoint that clears and reseeds the Finance database so a fresh, fully
// populated "tenant" dataset (invoices/bills/GL/banking/payroll) is available on demand.
// Mirrors the HR/Sales/Inventory tenant-reset endpoints.
app.MapPost("/api/finance/tenant-reset", async (FinanceDbContext context) =>
{
    context.JournalLines.RemoveRange(context.JournalLines);
    context.JournalEntries.RemoveRange(context.JournalEntries);
    context.Accounts.RemoveRange(context.Accounts);
    context.BankTransactions.RemoveRange(context.BankTransactions);
    context.BankAccounts.RemoveRange(context.BankAccounts);
    context.CollectionActivities.RemoveRange(context.CollectionActivities);
    context.VendorPayments.RemoveRange(context.VendorPayments);
    context.BillLineItems.RemoveRange(context.BillLineItems);
    context.Bills.RemoveRange(context.Bills);
    context.Payments.RemoveRange(context.Payments);
    context.InvoiceLineItems.RemoveRange(context.InvoiceLineItems);
    context.Invoices.RemoveRange(context.Invoices);
    context.PayRuns.RemoveRange(context.PayRuns);
    context.ReceivedTimesheets.RemoveRange(context.ReceivedTimesheets);
    context.EmployeeWageRates.RemoveRange(context.EmployeeWageRates);
    context.PayrollConfigs.RemoveRange(context.PayrollConfigs);
    await context.SaveChangesAsync();

    await new FinanceSeeder(context).SeedAsync();

    return Results.Ok(new { message = "Finance tenant database reset and reseeded." });
}).AllowAnonymousTenant().AllowAnonymous();

// Initialize database on startup. Runs in all environments so the active database
// (SQLite demo or SQL Server production) is created/migrated on first deploy.
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();

        if (db.Database.IsRelational())
        {
            Console.WriteLine("Applying Finance database migrations...");
            db.Database.Migrate();
            Console.WriteLine("✓ Finance database migrations applied");
        }
        else
        {
            Console.WriteLine("✓ In-memory database ready for Finance Service");
            db.Database.EnsureCreated();
        }

        await new FinanceSeeder(db).SeedAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️  Warning: Finance database initialization failed: {ex.Message}");
    }
}

app.Run();

// Exposed so WebApplicationFactory<Program> can bootstrap the API in functional tests.
public partial class Program { }

