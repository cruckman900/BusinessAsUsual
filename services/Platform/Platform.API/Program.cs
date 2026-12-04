using Platform.Application;
using Platform.Infrastructure;
using BusinessAsUsual.Infrastructure;
using BusinessAsUsual.Infrastructure.Extensions;
using BusinessAsUsual.Infrastructure.Middleware;
using Microsoft.AspNetCore.Authorization;

// Load environment variables (.env.local/.env.ci or AWS Secrets Manager in Production) so
// secrets such as JWT_SIGNING_KEY are populated before configuration/services are built.
await ConfigLoader.LoadEnvironmentVariables();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowShell", policy =>
    {
        policy.WithOrigins("http://localhost:5139", "https://localhost:7139")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add Platform layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// JWT bearer authentication - validates tokens issued by Platform.Application's AuthService.
// Shared Jwt:Issuer/Audience/Key(JWT_SIGNING_KEY) configuration must match across every service API.
builder.Services.AddSharedJwtAuthentication(builder.Configuration);

// Permission-based authorization policies: each policy requires the named "permission" claim.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Permission:Platform.Permissions.Assign", policy =>
        policy.RequireClaim("permission", Platform.Domain.Entities.PermissionCatalog.Platform.PermissionsAssign));
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowShell");

// Authentication must run before tenant resolution so context.User claims (CompanyId,
// TenantDb) are populated for TenantResolutionMiddleware to read.
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();

