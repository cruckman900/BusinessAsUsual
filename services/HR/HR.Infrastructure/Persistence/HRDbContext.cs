using HR.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HR.Infrastructure.Persistence;

/// <summary>
/// HR Database Context (provider-agnostic base). Concrete provider-specific subclasses
/// (<see cref="HRSqliteDbContext"/> for demo persistence, <see cref="HRSqlServerDbContext"/>
/// for production) each carry their own EF Core migrations, since migrations are tied to a
/// specific provider and cannot be shared between SQLite and SQL Server.
/// </summary>
public abstract class HRDbContext : DbContext
{
    protected HRDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<EmployeeDepartment> EmployeeDepartments => Set<EmployeeDepartment>();
    public DbSet<DepartmentManager> DepartmentManagers => Set<DepartmentManager>();
    public DbSet<TrainingCompletion> TrainingCompletions => Set<TrainingCompletion>();
    public DbSet<Applicant> Applicants => Set<Applicant>();
    public DbSet<PerformanceReview> PerformanceReviews => Set<PerformanceReview>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CompensationRecord> CompensationRecords => Set<CompensationRecord>();
    public DbSet<TimeOffRequest> TimeOffRequests => Set<TimeOffRequest>();
    public DbSet<EmployeeDemographics> EmployeeDemographics => Set<EmployeeDemographics>();
    public DbSet<Timesheet> Timesheets => Set<Timesheet>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Employee Configuration
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.PersonalEmail).HasMaxLength(255);
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.JobTitle).HasMaxLength(100);
            entity.Property(e => e.WorkLocation).HasMaxLength(100);
            entity.Property(e => e.SalaryGrade).HasMaxLength(50);
            entity.Property(e => e.AddressLine1).HasMaxLength(200);
            entity.Property(e => e.AddressLine2).HasMaxLength(200);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.State).HasMaxLength(100);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.Country).HasMaxLength(100);
            entity.Property(e => e.EmergencyContactName).HasMaxLength(100);
            entity.Property(e => e.EmergencyContactPhone).HasMaxLength(20);
            entity.Property(e => e.EmergencyContactRelationship).HasMaxLength(50);
            entity.Property(e => e.TerminationReason).HasMaxLength(500);

#pragma warning disable CS0618 // Type or member is obsolete - configuring legacy Department field for backward compatibility
            // Legacy department field - keep for backward compatibility
            entity.Property(e => e.Department).HasMaxLength(100);
#pragma warning restore CS0618

            entity.Property(e => e.Status).IsRequired().HasConversion<string>();
            entity.Property(e => e.EmploymentType).IsRequired().HasConversion<string>();

            entity.HasIndex(e => e.Email).IsUnique();

            // Self-referencing relationship for Manager-DirectReports
            entity.HasOne(e => e.Manager)
                  .WithMany(e => e.DirectReports)
                  .HasForeignKey(e => e.ManagerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Department Configuration
        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Name).IsRequired().HasMaxLength(100);
            entity.Property(d => d.Description).HasMaxLength(500);
            entity.Property(d => d.Code).HasMaxLength(20);
            entity.Property(d => d.Location).HasMaxLength(100);
            entity.Property(d => d.CostCenter).HasMaxLength(50);

            entity.HasIndex(d => d.Name);
            entity.HasIndex(d => d.Code);

            // Self-referencing relationship for Parent-SubDepartments (hierarchy)
            entity.HasOne(d => d.ParentDepartment)
                  .WithMany(d => d.SubDepartments)
                  .HasForeignKey(d => d.ParentDepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);

#pragma warning disable CS0618 // Type or member is obsolete - configuring legacy Manager relationship for backward compatibility
            // Legacy single manager relationship - keep for backward compatibility
            entity.HasOne(d => d.Manager)
                  .WithMany()
                  .HasForeignKey(d => d.ManagerEmployeeId)
                  .OnDelete(DeleteBehavior.SetNull);
#pragma warning restore CS0618
        });

        // EmployeeDepartment Junction Configuration
        modelBuilder.Entity<EmployeeDepartment>(entity =>
        {
            entity.HasKey(ed => new { ed.EmployeeId, ed.DepartmentId });

            entity.HasOne(ed => ed.Employee)
                  .WithMany(e => e.EmployeeDepartments)
                  .HasForeignKey(ed => ed.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ed => ed.Department)
                  .WithMany(d => d.EmployeeDepartments)
                  .HasForeignKey(ed => ed.DepartmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(ed => ed.IsPrimary);
            entity.HasIndex(ed => ed.LeftDate);
        });

        // DepartmentManager Junction Configuration
        modelBuilder.Entity<DepartmentManager>(entity =>
        {
            entity.HasKey(dm => new { dm.DepartmentId, dm.ManagerId });

            entity.HasOne(dm => dm.Department)
                  .WithMany(d => d.DepartmentManagers)
                  .HasForeignKey(dm => dm.DepartmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(dm => dm.Manager)
                  .WithMany(e => e.ManagedDepartments)
                  .HasForeignKey(dm => dm.ManagerId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Property(dm => dm.ManagerRole).HasMaxLength(100);
            entity.HasIndex(dm => dm.IsPrimary);
        });

        // Timesheet Configuration
        //
        // A Timesheet now represents a single work *session/shift* rather than
        // a whole calendar day: employees may legitimately start-day more than
        // once per date (e.g. split shifts), and a shift that starts at 22:00
        // and ends at 06:00 spans two calendar dates. WorkDate records the date
        // the session *started* and is therefore no longer unique per
        // employee/day.
        //
        // What must stay unique is "at most one Open session per employee at a
        // time" - a filtered unique index on (CompanyId, EmployeeId) where
        // Status = 'Open' enforces that directly in the database. This keeps
        // the same race-safety property the old (CompanyId, EmployeeId,
        // WorkDate) unique index gave
        // (TimekeepingService.GetOrCreateSessionTimesheetAsync's find-or-create
        // read can still race between two near-simultaneous start-day punches;
        // the losing insert now fails this filtered unique index instead of the
        // old date-scoped one) while also naturally doubling as the
        // idempotency guard for a duplicate start-day punch: the retry loop
        // re-reads and finds the winner's now-committed Open row and reuses it
        // instead of creating a second session.
        modelBuilder.Entity<Timesheet>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.EmployeeName).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Status).IsRequired().HasConversion<string>();

            entity.HasIndex(t => new { t.CompanyId, t.EmployeeId, t.WorkDate });

            // Filtered-index predicate syntax differs by provider (SQLite uses
            // plain/double-quoted SQL expressions; SQL Server requires
            // bracketed identifiers and an N'...' string literal), so pick the
            // right predicate for whichever provider subclass is active.
            var openSessionFilter = Database.IsSqlite()
                ? "\"Status\" = 'Open'"
                : "[Status] = N'Open'";

            entity.HasIndex(t => new { t.CompanyId, t.EmployeeId })
                  .IsUnique()
                  .HasFilter(openSessionFilter)
                  .HasDatabaseName("IX_Timesheets_CompanyId_EmployeeId_OpenSession");
            entity.HasIndex(t => t.Status);

            entity.HasMany(t => t.Entries)
                  .WithOne()
                  .HasForeignKey("TimesheetId")
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // TimeEntry Configuration
        modelBuilder.Entity<TimeEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(50);

            entity.HasIndex(e => new { e.CompanyId, e.EmployeeId, e.WorkDate });
            entity.HasIndex(e => e.PunchedAtUtc);
        });

        // TrainingCompletion Configuration
        modelBuilder.Entity<TrainingCompletion>(entity =>
        {
            entity.HasKey(tc => tc.Id);

            entity.Property(tc => tc.CourseName).IsRequired().HasMaxLength(200);
            entity.Property(tc => tc.CertificateNumber).HasMaxLength(100);
            entity.Property(tc => tc.CompletionDate).IsRequired();
            entity.Property(tc => tc.RecordedAt).IsRequired();

            entity.HasOne(tc => tc.Employee)
                  .WithMany(e => e.TrainingCompletions)
                  .HasForeignKey(tc => tc.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Index for idempotency check
            entity.HasIndex(tc => tc.SourceEventId).IsUnique();

            // Index for querying completions by employee
            entity.HasIndex(tc => tc.EmployeeId);

            // Index for querying completions by course
            entity.HasIndex(tc => tc.CourseId);

            // Index for querying recent completions
            entity.HasIndex(tc => tc.CompletionDate);
        });

        // Applicant Configuration
        modelBuilder.Entity<Applicant>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Name).IsRequired().HasMaxLength(200);
            entity.Property(a => a.Email).IsRequired().HasMaxLength(255);
            entity.Property(a => a.Position).HasMaxLength(200);
            entity.Property(a => a.Experience).HasMaxLength(100);
            entity.Property(a => a.Phone).HasMaxLength(20);
            entity.Property(a => a.Resume).HasMaxLength(500);
            entity.Property(a => a.Status).IsRequired().HasConversion<string>();

            entity.HasIndex(a => a.CompanyId);
            entity.HasIndex(a => a.Status);
        });

        // PerformanceReview Configuration
        modelBuilder.Entity<PerformanceReview>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.ReviewerName).HasMaxLength(200);
            entity.Property(r => r.ReviewCycle).HasMaxLength(100);
            entity.Property(r => r.Notes).HasMaxLength(2000);
            entity.Property(r => r.Status).IsRequired().HasConversion<string>();

            entity.HasOne(r => r.Employee)
                  .WithMany()
                  .HasForeignKey(r => r.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => r.CompanyId);
            entity.HasIndex(r => r.DueDate);
            entity.HasIndex(r => r.Status);
        });

        // Course Configuration
        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Title).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Category).HasMaxLength(100);
            entity.Property(c => c.Instructor).HasMaxLength(200);
            entity.Property(c => c.Duration).HasMaxLength(50);
            entity.Property(c => c.Format).HasMaxLength(50);
            entity.Property(c => c.Description).HasMaxLength(1000);
            entity.Property(c => c.Status).IsRequired().HasConversion<string>();

            entity.HasIndex(c => c.CompanyId);
            entity.HasIndex(c => c.Status);
        });

        // CompensationRecord Configuration
        modelBuilder.Entity<CompensationRecord>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Currency).IsRequired().HasMaxLength(10);
            entity.Property(c => c.Reason).HasMaxLength(500);
            entity.Property(c => c.AnnualSalary).HasColumnType("decimal(18,2)");
            entity.Property(c => c.ChangeType).IsRequired().HasConversion<string>();

            entity.HasOne(c => c.Employee)
                  .WithMany()
                  .HasForeignKey(c => c.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(c => c.CompanyId);
            entity.HasIndex(c => c.EmployeeId);
            entity.HasIndex(c => c.IsCurrent);
        });

        // TimeOffRequest Configuration
        modelBuilder.Entity<TimeOffRequest>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Notes).HasMaxLength(500);
            entity.Property(t => t.Hours).HasColumnType("decimal(10,2)");
            entity.Property(t => t.AnnualBalanceHours).HasColumnType("decimal(10,2)");
            entity.Property(t => t.Type).IsRequired().HasConversion<string>();
            entity.Property(t => t.Status).IsRequired().HasConversion<string>();

            entity.HasOne(t => t.Employee)
                  .WithMany()
                  .HasForeignKey(t => t.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => t.CompanyId);
            entity.HasIndex(t => t.EmployeeId);
            entity.HasIndex(t => t.Status);
            entity.HasIndex(t => t.StartDate);
        });

        // EmployeeDemographics Configuration
        modelBuilder.Entity<EmployeeDemographics>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Gender).HasMaxLength(50);
            entity.Property(d => d.EthnicityGroup).HasMaxLength(100);

            entity.HasOne(d => d.Employee)
                  .WithMany()
                  .HasForeignKey(d => d.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(d => d.CompanyId);
            entity.HasIndex(d => d.EmployeeId).IsUnique();
        });
    }
}
