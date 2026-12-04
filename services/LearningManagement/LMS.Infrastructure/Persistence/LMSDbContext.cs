using Microsoft.EntityFrameworkCore;
using LMS.Domain.Entities;
using System.Text.Json;
using BusinessAsUsual.Application.Services;

namespace LMS.Infrastructure.Persistence;

/// <summary>
/// LMS Database Context (provider-agnostic base). Concrete provider-specific subclasses
/// (<see cref="LMSSqliteDbContext"/> for demo persistence, <see cref="LMSSqlServerDbContext"/>
/// for production) each carry their own EF Core migrations, since migrations are tied to a
/// specific provider. Repositories and other consumers depend only on this base type.
/// </summary>
public abstract class LMSDbContext : DbContext
{
    private ITenantContext? _tenantContext;

    // This constructor intentionally takes ONLY (non-generic) DbContextOptions. ITenantContext
    // must NOT be a constructor parameter (even as an optional one), because
    // IDbContextFactory<T> is registered as a singleton and creates instances using the
    // application's ROOT service provider. ActivatorUtilities still attempts to resolve any
    // DI-registered service type for constructor parameters (including optional ones) before
    // falling back to the default value, and resolving a scoped service (ITenantContext) from
    // the root provider throws InvalidOperationException ("Cannot resolve scoped service ...
    // from root provider") rather than yielding null. Callers must set TenantContext explicitly
    // after construction instead (see the property below), using an ITenantContext resolved
    // from their own scope.
    protected LMSDbContext(DbContextOptions options) : base(options)
    {
    }

    // Allows repositories that create this context via IDbContextFactory to supply the
    // current scope's tenant context after construction, since it cannot be injected through
    // the constructor in that path (see constructor remarks above).
    public ITenantContext? TenantContext
    {
        get => _tenantContext;
        set => _tenantContext = value;
    }

    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<ContentBlock> ContentBlocks => Set<ContentBlock>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<CourseCompletion> CourseCompletions => Set<CourseCompletion>();
    public DbSet<LearnerProgress> LearnerProgresses => Set<LearnerProgress>();

    // New assignment and progress tracking tables
    public DbSet<CourseAssignment> CourseAssignments => Set<CourseAssignment>();
    public DbSet<DetailedLearnerProgress> DetailedLearnerProgress => Set<DetailedLearnerProgress>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // Learning paths
    public DbSet<LearningPath> LearningPaths => Set<LearningPath>();
    public DbSet<LearningPathCourse> LearningPathCourses => Set<LearningPathCourse>();
    public DbSet<LearningPathEnrollment> LearningPathEnrollments => Set<LearningPathEnrollment>();
    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();

    // Gamification
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<EarnedBadge> EarnedBadges => Set<EarnedBadge>();
    public DbSet<Achievement> Achievements => Set<Achievement>();
    public DbSet<LearnerGamification> LearnerGamifications => Set<LearnerGamification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Course configuration
        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.Tags)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());
        });

        // Module configuration
        modelBuilder.Entity<Module>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.HasOne(e => e.Course)
                .WithMany(e => e.Modules)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Lesson configuration
        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.HasOne(e => e.Module)
                .WithMany(e => e.Lessons)
                .HasForeignKey(e => e.ModuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ContentBlock configuration: a ContentBlock can reach Lessons via two paths -
        // directly through LessonId (Cascade), and indirectly through QuizId -> Quiz.LessonId
        // (also Cascade). SQL Server treats SetNull as a cascading action too, so having
        // both reach Lessons triggers "multiple cascade paths". The Quiz link is set to
        // NoAction since the Lesson link is the primary ownership relationship.
        modelBuilder.Entity<ContentBlock>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.JsonContent).IsRequired();
            entity.HasOne(e => e.Lesson)
                .WithMany(e => e.ContentBlocks)
                .HasForeignKey(e => e.LessonId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Quiz)
                .WithMany()
                .HasForeignKey(e => e.QuizId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // Quiz configuration: a Quiz can reach Courses via two paths - directly through
        // CourseId, and indirectly through LessonId -> Modules -> Courses. SQL Server
        // rejects having both paths cascade (multiple cascade paths), so the direct
        // Course link is set to NoAction; deleting a Course still removes its Quizzes
        // via the Lesson -> Module -> Course cascade chain when LessonId is set, and
        // via the Lesson cascade when CourseId-only quizzes exist, callers must clean
        // up as needed.
        modelBuilder.Entity<Quiz>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.HasOne(e => e.Lesson)
                .WithMany(e => e.Quizzes)
                .HasForeignKey(e => e.LessonId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);
            entity.HasOne(e => e.Course)
                .WithMany(e => e.Quizzes)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);
        });

        // CoursePrerequisite configuration: both FKs point to Courses, so at least one
        // must use NoAction (rather than the Cascade convention default for required
        // relationships) to avoid SQL Server's "multiple cascade paths" schema-creation
        // error when both relationships would otherwise cascade into the same table.
        modelBuilder.Entity<CoursePrerequisite>(entity =>
        {
            entity.HasOne(e => e.Course)
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.PrerequisiteCourse)
                .WithMany()
                .HasForeignKey(e => e.PrerequisiteCourseId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // Question configuration
        modelBuilder.Entity<Question>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.QuestionText).IsRequired();
            entity.HasOne(e => e.Quiz)
                .WithMany(e => e.Questions)
                .HasForeignKey(e => e.QuizId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // QuestionOption configuration
        modelBuilder.Entity<QuestionOption>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OptionText).IsRequired();
            entity.HasOne(e => e.Question)
                .WithMany(e => e.Options)
                .HasForeignKey(e => e.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // QuizAttempt configuration
        modelBuilder.Entity<QuizAttempt>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeId).IsRequired();
            entity.HasOne(e => e.Quiz)
                .WithMany(e => e.Attempts)
                .HasForeignKey(e => e.QuizId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Answer configuration
        modelBuilder.Entity<Answer>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SelectedOptionIds)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions?)null) ?? new List<Guid>());
            entity.HasOne(e => e.QuizAttempt)
                .WithMany(e => e.Answers)
                .HasForeignKey(e => e.QuizAttemptId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Question)
                .WithMany(e => e.Answers)
                .HasForeignKey(e => e.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Assignment configuration: reaches Courses both directly (Cascade) and indirectly
        // via Completion -> CourseCompletion -> Course (Cascade). The Completion link is
        // set to NoAction to avoid multiple cascade paths.
        modelBuilder.Entity<Assignment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeId).IsRequired();
            entity.HasOne(e => e.Course)
                .WithMany(e => e.Assignments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Completion)
                .WithMany()
                .HasForeignKey(e => e.CompletionId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // CourseCompletion configuration: reaches Courses both directly (Cascade) and
        // indirectly via FinalAssessmentAttempt -> QuizAttempt -> Quiz -> Course/Lesson
        // (cascading). The FinalAssessmentAttempt link is set to NoAction to avoid the
        // resulting multiple cascade paths.
        modelBuilder.Entity<CourseCompletion>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeId).IsRequired();
            entity.Property(e => e.ProgressData).IsRequired();
            entity.HasOne(e => e.Course)
                .WithMany(e => e.Completions)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.FinalAssessmentAttempt)
                .WithMany()
                .HasForeignKey(e => e.FinalAssessmentAttemptId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // LearnerProgress configuration
        modelBuilder.Entity<LearnerProgress>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeId).IsRequired();
            entity.Property(e => e.CompletedModules)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions?)null) ?? new List<Guid>());
            entity.Property(e => e.CompletedLessons)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions?)null) ?? new List<Guid>());
            entity.Property(e => e.CompletedQuizzes)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions?)null) ?? new List<Guid>());
            entity.HasOne(e => e.Course)
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MediaAsset configuration
        modelBuilder.Entity<MediaAsset>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.OriginalFileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.StoragePath).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ThumbnailPath).HasMaxLength(500);
            entity.Property(e => e.UploadedBy).IsRequired().HasMaxLength(256);
            entity.HasOne(e => e.Course)
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });

        // Apply tenant (CompanyId) global query filter to all BaseEntity-derived types.
        // The filter closes over 'this' so it re-evaluates CurrentCompanyId per query using the live tenant context.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "e");
                var property = System.Linq.Expressions.Expression.Property(parameter, nameof(BaseEntity.CompanyId));
                // Explicitly type the constant as LMSDbContext (not the runtime-derived provider
                // subclass, e.g. LMSSqlServerDbContext) since CurrentCompanyId is a private property
                // declared only on this base class. Expression.Constant(this) would otherwise infer
                // the subclass's runtime type via this.GetType(), and private members declared on a
                // base class cannot be found via reflection against a derived type, causing
                // "Instance property 'CurrentCompanyId' is not defined for type '...'" at model-build time.
                var contextConst = System.Linq.Expressions.Expression.Constant(this, typeof(LMSDbContext));
                var currentCompanyIdProp = System.Linq.Expressions.Expression.Property(contextConst, nameof(CurrentCompanyId));
                var body = System.Linq.Expressions.Expression.Equal(property, currentCompanyIdProp);
                var lambda = System.Linq.Expressions.Expression.Lambda(body, parameter);
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }
    }

    private static readonly Guid DefaultDemoCompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private Guid CurrentCompanyId => _tenantContext != null && _tenantContext.IsResolved
        ? _tenantContext.CompanyId
        : DefaultDemoCompanyId;

    public override int SaveChanges()
    {
        StampTenantId();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenantId();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void StampTenantId()
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CompanyId == Guid.Empty)
            {
                entry.Entity.CompanyId = CurrentCompanyId;
            }
        }
    }
}
