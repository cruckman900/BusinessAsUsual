using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;


namespace Platform.Infrastructure.Data;

/// <summary>
/// Registers the Platform DbContext against either the SQLite demo provider or the SQL Server
/// production provider, based on the "UseDemoDatabase" configuration flag (defaults to true
/// for local/demo runs). Both provider-specific contexts derive from the shared
/// <see cref="PlatformDbContext"/> base type, so repositories depend only on that base type.
/// </summary>
public static class PlatformDbContextRegistration
{
    public static IServiceCollection AddPlatformDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("PlatformDb")
                ?? AppDataPathProvider.GetSqliteConnectionString("platform.db");

            services.AddDbContext<PlatformSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<PlatformDbContext>(sp => sp.GetRequiredService<PlatformSqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("PlatformDb")
                ?? "Server=localhost;Database=BusinessAsUsual_Platform;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<PlatformSqlServerDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null)));
            services.AddScoped<PlatformDbContext>(sp => sp.GetRequiredService<PlatformSqlServerDbContext>());
        }

        return services;
    }
}
