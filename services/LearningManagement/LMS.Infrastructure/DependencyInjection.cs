using LMS.Infrastructure.Persistence;
using LMS.Infrastructure.Storage;
using LMS.Infrastructure.Repositories;
using LMS.Infrastructure.Data;
using LMS.Infrastructure.Services;
using LMS.Application.Services;
using LMS.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using BusinessAsUsual.Application.Services;

namespace LMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLMSInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string? sqlServerConnectionString = null)
    {
        // Add tenant context. Uses TryAdd so a host that already registered its own
        // ITenantContext/ITenantContextAccessor (e.g. the Blazor shell, which pre-seeds a default
        // tenant so prerendered pages have a resolved tenant before any circuit exists) is not
        // silently clobbered by this module's own unconfigured registration.
        services.TryAddScoped<ITenantContext, TenantContext>();
        services.TryAddSingleton<ITenantContextAccessor, TenantContextAccessor>();

        // Add DbContext factory so components/repositories that live for the lifetime of a
        // Blazor Server circuit (rather than a single request) can create short-lived,
        // independent DbContext instances on demand. Sharing one scoped DbContext across
        // concurrent operations on the same circuit is not thread-safe and can surface as
        // misleading EF Core exceptions (e.g. optimistic-concurrency / "expected to affect
        // 1 row(s)" errors) when two saves overlap. AddDbContextFactory also registers a
        // scoped context itself (resolved via the factory), so a separate AddDbContext
        // call is not needed - and must be avoided, since AddDbContextFactory registers
        // IDbContextFactory<T> as a singleton, which cannot consume the scoped
        // DbContextOptions<T> that AddDbContext would otherwise register.
        //
        // Uses either the SQLite demo provider or the SQL Server production provider, based
        // on the "UseDemoDatabase" configuration flag (defaults to true for local/demo runs).
        // Both provider-specific contexts derive from the shared LMSDbContext base type, so
        // repositories/consumers depend only on that base type.
        var useDemoDatabase = configuration.GetValue<bool>("UseDemoDatabase", true);

        if (useDemoDatabase)
        {
            var connectionString = configuration.GetConnectionString("LMSDatabase") ?? "Data Source=lms.db";
            services.AddDbContextFactory<LMSSqliteDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<LMSDbContext>(sp => sp.GetRequiredService<LMSSqliteDbContext>());
            // Repositories that create their own short-lived contexts (e.g. MediaAssetRepository)
            // depend on IDbContextFactory<LMSDbContext> (the shared base type), not the
            // provider-specific IDbContextFactory<LMSSqliteDbContext> that AddDbContextFactory
            // above actually registers. Bridge the two so both resolve to the same singleton.
            services.AddSingleton<IDbContextFactory<LMSDbContext>>(sp =>
                new LMSDbContextFactoryAdapter<LMSSqliteDbContext>(sp.GetRequiredService<IDbContextFactory<LMSSqliteDbContext>>()));
        }
        else
        {
            var connectionString = sqlServerConnectionString
                ?? configuration.GetConnectionString("LMSDatabase")
                ?? "Server=localhost;Database=BusinessAsUsual_LMS;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContextFactory<LMSSqlServerDbContext>(options => options.UseSqlServer(connectionString));
            services.AddScoped<LMSDbContext>(sp => sp.GetRequiredService<LMSSqlServerDbContext>());
            // See comment in the SQLite branch above - bridges IDbContextFactory<LMSDbContext>.
            services.AddSingleton<IDbContextFactory<LMSDbContext>>(sp =>
                new LMSDbContextFactoryAdapter<LMSSqlServerDbContext>(sp.GetRequiredService<IDbContextFactory<LMSSqlServerDbContext>>()));
        }

        // Add Blob Storage
        services.AddScoped<IBlobStorageService, LocalFileStorageService>();

        // Add Services
        services.AddScoped<ICertificateGenerator, CertificateGenerator>();
        services.AddScoped<ICertificatePdfService, CertificatePdfService>();
        services.AddScoped<IMediaStorageService, MediaStorageService>();
        services.AddScoped<IReportGenerationService, CsvReportGenerationService>();

        // Add Repositories
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IAssignmentRepository, AssignmentRepository>();
        services.AddScoped<ICourseCompletionRepository, CourseCompletionRepository>();
        services.AddScoped<ILearnerProgressRepository, LearnerProgressRepository>();
        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<IQuizAttemptRepository, QuizAttemptRepository>();
        services.AddScoped<ICertificateRepository, CertificateRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IMediaAssetRepository, MediaAssetRepository>();
        services.AddScoped<ILearningPathRepository, LearningPathRepository>();
        services.AddScoped<ILearningPathEnrollmentRepository, LearningPathEnrollmentRepository>();
        services.AddScoped<ICoursePrerequisiteRepository, CoursePrerequisiteRepository>();
        services.AddScoped<ILearnerGamificationRepository, LearnerGamificationRepository>();
        services.AddScoped<IBadgeRepository, BadgeRepository>();
        services.AddScoped<IEarnedBadgeRepository, EarnedBadgeRepository>();

        // Add Seed Data
        services.AddScoped<LMSSeedData>();

        return services;
    }
}
