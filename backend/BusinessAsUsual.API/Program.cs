using Amazon.CloudWatch;
using BusinessAsUsual.API.Common;
using BusinessAsUsual.Application.Common;
using BusinessAsUsual.Application.Database;
using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Application.Services.Provisioning;
using BusinessAsUsual.Infrastructure;
using BusinessAsUsual.Infrastructure.Database;
using BusinessAsUsual.Infrastructure.Extensions;
using BusinessAsUsual.Infrastructure.Middleware;
using BusinessAsUsual.Infrastructure.Monitoring;
using BusinessAsUsual.Infrastructure.Provisioning;
using DotNetEnv;
using Microsoft.Data.SqlClient;

namespace BusinessAsUsual.API
{
    /// <summary>
    /// Entry point for BusinessAsUsual.API
    /// </summary>
#pragma warning disable S1118 // Utility classes should not have public constructors
    public class Program
#pragma warning restore S1118
    {
        /// <summary>
        /// Main entry point for the BusinessAsUsual.API application.
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public static async Task Main(string[] args)
        {
            // Load environment variables from .env
            await ConfigLoader.LoadEnvironmentVariables();
            Env.Load();

            var connString = ConfigLoader.Get("AWS_SQL_CONNECTION_STRING");

            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container
            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.SetMinimumLevel(LogLevel.Information);

            // Optional: register shared services
            //TODO: builder.Services.AddBusinessAsUsualServices();

            builder.Services.AddSingleton<IAppEnvironment, AppEnvironment>();
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddSingleton<ITenantContextAccessor, TenantContextAccessor>();
            builder.Services.AddScoped<IProvisioningService, ProvisioningService>();

            // When no SQL Server connection string is configured (e.g. local demo/video recording
            // environments), fall back to a SQLite-backed provisioning implementation so tenant
            // creation still works end-to-end without requiring a real SQL Server instance.
            if (string.IsNullOrWhiteSpace(connString))
            {
                Console.WriteLine("ℹ️ No AWS_SQL_CONNECTION_STRING configured — using SQLite-backed provisioning for tenants.");
                builder.Services.AddScoped<IProvisioningDb>(_ => new SqliteProvisioningDb());
            }
            else
            {
                builder.Services.AddScoped<IProvisioningDb, ProvisioningDb>();
            }

            builder.Services.AddPlatformMetrics();

            if (builder.Environment.IsProduction())
            {
                builder.Services.AddAWSService<IAmazonCloudWatch>();
                builder.Services.AddSingleton<IMetricPublisher, CloudWatchMetricPublisher>();
            }

            // Validate connection string (skip the SQL Server readiness wait when using the SQLite fallback)
            if (string.IsNullOrWhiteSpace(connString))
            {
                Console.WriteLine("ℹ️ AWS_SQL_CONNECTION_STRING is missing or empty; SQLite fallback is active.");
            }
            else
            {
                // Connect to 'master' (not the not-yet-existing 'BusinessAsUsual' database) while
                // waiting for SQL Server to come up, since opening a connection with an explicit,
                // missing InitialCatalog fails the login outright (error 18456, state 38) rather
                // than just being unreachable. This matters on a fresh/empty volume (e.g. after
                // `docker compose down -v`), where the 'BusinessAsUsual' database does not exist yet.
                var masterConnString = connString.Replace("Database=BusinessAsUsual", "Database=master");

                var retries = 10;
                while (retries > 0)
                {
                    try
                    {
                        using var conn = new SqlConnection(masterConnString);
                        await conn.OpenAsync();
                        Console.WriteLine("✅ SQL Server is ready.");
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⏳ Waiting for SQL Server... {ex.Message}");
                        Thread.Sleep(2000);
                        retries--;
                    }
                }

                if (retries == 0)
                {
                    Console.WriteLine("❌ SQL Server did not become ready in time.");
                }
                else
                {
                    // Now that SQL Server itself is reachable, ensure the 'BusinessAsUsual' master
                    // database (and its Companies table) exists before the app starts serving
                    // requests, since nothing else creates it automatically at startup.
                    try
                    {
                        var provisioningDb = new ProvisioningDb();
                        await provisioningDb.EnsureMasterDatabaseExistsAsync();
                        Console.WriteLine("✅ BusinessAsUsual master database is ready.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Failed to ensure master database exists: {ex.Message}");
                    }
                }
            }

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAdmin",
                    policy =>
                    {
                        policy.WithOrigins(
                            "https://localhost:7229",               // local web
                            "https://localhost:7238",               // local Admin
                            "https://businessasusual.work",         // live web
                            "https://www.businessasusual.work",     // live web (www)
                            "https://admin.businessasusual.work"    // live admin
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                    });
            });

            var app = builder.Build();

            if (app.Environment.IsProduction())
            {
                app.UseMiddleware<RequestMetricsMiddleware>();
            }

            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseRouting();
            app.UseAuthorization();
            app.UseCors("AllowAdmin");
            app.UseMiddleware<TenantResolutionMiddleware>();

            app.MapControllers();

            await app.RunAsync();
        }
    }
}
