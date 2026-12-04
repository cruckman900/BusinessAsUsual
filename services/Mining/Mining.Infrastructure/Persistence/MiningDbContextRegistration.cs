using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Persistence;

/// <summary>
/// Registers the Mining DbContext against either the SQLite demo provider or the SQL
/// Server production provider, based on "UseDemoDatabase" (defaults to true). Mirrors
/// HRDbContextRegistration.
/// </summary>
public static class MiningDbContextRegistration
{
    public static IServiceCollection AddMiningDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("MiningDatabase")
                ?? AppDataPathProvider.GetSqliteConnectionString("mining.db");

            services.AddDbContext<MiningSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<MiningDbContext>(sp => sp.GetRequiredService<MiningSqliteDbContext>());
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("MiningDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_Mining;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<MiningSqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<MiningDbContext>(sp => sp.GetRequiredService<MiningSqlServerDbContext>());
        }

        return services;
    }
}
