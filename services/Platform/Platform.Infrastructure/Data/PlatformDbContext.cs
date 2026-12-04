using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Platform.Application.Services;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Data;

/// <summary>
/// Platform Database Context (provider-agnostic base). Concrete provider-specific subclasses
/// (<see cref="PlatformSqliteDbContext"/> for demo persistence, <see cref="PlatformSqlServerDbContext"/>
/// for production) each carry their own EF Core migrations.
/// <para>
/// Also implements <see cref="IDataProtectionKeyContext"/> so the shared ASP.NET Core Data
/// Protection key ring (used by <c>BusinessAsUsual.Shared.Auth</c>'s cookie authentication
/// scheme) is persisted here. Storing keys in the Platform database - rather than per-app local
/// disk - lets every host (the shell and each service's standalone *.Web app, e.g. LMS.Web)
/// unprotect the same authentication cookie, which is what makes a single shell login carry
/// over when a user is redirected into a standalone service app under the same parent domain.
/// </para>
/// </summary>
public abstract class PlatformDbContext : DbContext, IDataProtectionKeyContext
{
    protected PlatformDbContext(DbContextOptions options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey> DataProtectionKeys => Set<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<ImportHistory> ImportHistories => Set<ImportHistory>();
    public DbSet<MappingTemplate> MappingTemplates => Set<MappingTemplate>();
    public DbSet<IntegrationConnection> IntegrationConnections => Set<IntegrationConnection>();
    public DbSet<SupportedLanguage> SupportedLanguages => Set<SupportedLanguage>();
    public DbSet<ReportRun> ReportRuns => Set<ReportRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Username).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.EmployeeId);
            entity.Property(e => e.MustChangePassword);
            entity.Property(e => e.IsSystemUser);
            entity.Ignore(e => e.FullName); // Computed property
        });

        // Role configuration
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
        });

        // Permission configuration
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Module).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Resource).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(50);
        });

        // UserRole junction configuration
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId });

            entity.HasOne(e => e.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // RolePermission junction configuration
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(e => new { e.RoleId, e.PermissionId });

            entity.HasOne(e => e.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(e => e.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // UserPermission override configuration
        modelBuilder.Entity<UserPermission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.PermissionId }).IsUnique();
            entity.Property(e => e.Reason).HasMaxLength(500);

            entity.HasOne(e => e.User)
                .WithMany(u => u.UserPermissions)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Permission)
                .WithMany(p => p.UserPermissions)
                .HasForeignKey(e => e.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ImportHistory configuration
        modelBuilder.Entity<ImportHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CompanyId, e.StartedAt });
            entity.HasIndex(e => e.TableName);
            entity.Property(e => e.TableName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.FileName).HasMaxLength(500);
        });

        // MappingTemplate configuration
        modelBuilder.Entity<MappingTemplate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CompanyId, e.TableName });
            entity.HasIndex(e => e.TemplateName);
            entity.Property(e => e.TableName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.TemplateName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.ConfigurationJson).IsRequired();
        });

        // IntegrationConnection configuration
        modelBuilder.Entity<IntegrationConnection>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CompanyId, e.Key }).IsUnique();
            entity.Property(e => e.Key).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Icon).HasMaxLength(200);
        });

        // SupportedLanguage configuration
        modelBuilder.Entity<SupportedLanguage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CompanyId, e.CultureCode }).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CultureCode).IsRequired().HasMaxLength(20);
        });

        // ReportRun configuration
        modelBuilder.Entity<ReportRun>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CompanyId, e.ReportKey }).IsUnique();
            entity.Property(e => e.ReportKey).IsRequired().HasMaxLength(100);
        });

        // Seed system permissions
        SeedSystemPermissions(modelBuilder);

        // Seed system roles
        SeedSystemRoles(modelBuilder);

        // Seed system role -> permission grants
        SeedSystemRolePermissions(modelBuilder);

        // Seed the built-in demo admin user (cannot be deleted via the Users admin UI)
        SeedDemoAdminUser(modelBuilder);
    }

    /// <summary>
    /// Fixed timestamp used for all seed data. Must be static (not <see cref="DateTime.UtcNow"/>)
    /// because EF Core's <c>HasData</c> snapshots are compared on every model build; a
    /// non-deterministic value causes a spurious "pending model changes" error at startup.
    /// </summary>
    private static readonly DateTime SeedTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Deterministically derives a stable <see cref="Guid"/> from a permission name so seed
    /// data doesn't require hand-maintaining hundreds of hardcoded GUIDs, while still producing
    /// the same Id every time EF regenerates the migration snapshot (required for <c>HasData</c>).
    /// </summary>
    private static Guid DeterministicId(string seed)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(seed));
        return new Guid(hash);
    }

    private static void SeedSystemRoles(ModelBuilder modelBuilder)
    {
        var adminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var managerRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var userRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                Id = adminRoleId,
                Name = "Administrator",
                Description = "Full system access across all modules",
                IsSystemRole = true,
                CreatedAt = SeedTimestamp
            },
            new Role
            {
                Id = managerRoleId,
                Name = "Manager",
                Description = "Departmental management access: approvals plus read/write on operational data",
                IsSystemRole = true,
                CreatedAt = SeedTimestamp
            },
            new Role
            {
                Id = userRoleId,
                Name = "User",
                Description = "Standard user access: read access plus day-to-day self-service actions",
                IsSystemRole = true,
                CreatedAt = SeedTimestamp
            }
        );
    }

    /// <summary>
    /// Fine-grained, per-module permission catalog. Names follow the
    /// <c>Module.Resource.Action</c> convention (see <see cref="PermissionCatalog"/>) so
    /// authorization policies and audit logs read naturally (e.g. "Finance.Payroll.Approve").
    /// </summary>
    private static void SeedSystemPermissions(ModelBuilder modelBuilder)
    {
        var definitions = new (string Name, string Description)[]
        {
            // Platform
            (PermissionCatalog.Platform.UsersCreate, "Create new users"),
            (PermissionCatalog.Platform.UsersRead, "View users"),
            (PermissionCatalog.Platform.UsersUpdate, "Update users"),
            (PermissionCatalog.Platform.UsersDelete, "Delete users"),
            (PermissionCatalog.Platform.RolesCreate, "Create new roles"),
            (PermissionCatalog.Platform.RolesRead, "View roles"),
            (PermissionCatalog.Platform.RolesUpdate, "Update roles"),
            (PermissionCatalog.Platform.RolesDelete, "Delete roles"),
            (PermissionCatalog.Platform.PermissionsRead, "View permissions"),
            (PermissionCatalog.Platform.PermissionsAssign, "Assign permissions to roles or users"),
            (PermissionCatalog.Platform.AuditLogsRead, "View audit logs"),
            (PermissionCatalog.Platform.CompanySettingsUpdate, "Update company/tenant settings"),

            // Finance
            (PermissionCatalog.Finance.ReceivablesRead, "View accounts receivable"),
            (PermissionCatalog.Finance.ReceivablesManage, "Manage customer invoices and collections"),
            (PermissionCatalog.Finance.PayablesRead, "View accounts payable"),
            (PermissionCatalog.Finance.PayablesManage, "Manage vendor bills and outgoing payments"),
            (PermissionCatalog.Finance.PaymentsRead, "View payments"),
            (PermissionCatalog.Finance.PaymentsRecord, "Record and reconcile incoming payments"),
            (PermissionCatalog.Finance.PayrollRead, "View payroll data"),
            (PermissionCatalog.Finance.PayrollRun, "Run pay cycles"),
            (PermissionCatalog.Finance.PayrollApprove, "Approve payroll runs"),
            (PermissionCatalog.Finance.ReportsRead, "View financial reports"),
            (PermissionCatalog.Finance.GeneralLedgerRead, "View the general ledger"),
            (PermissionCatalog.Finance.GeneralLedgerManage, "Post/adjust general ledger entries"),

            // HR
            (PermissionCatalog.HR.EmployeesRead, "View employee records"),
            (PermissionCatalog.HR.EmployeesManage, "Manage employee records"),
            (PermissionCatalog.HR.TimesheetsRead, "View timesheets"),
            (PermissionCatalog.HR.TimesheetsSubmit, "Submit timesheets"),
            (PermissionCatalog.HR.TimesheetsApprove, "Approve timesheets"),
            (PermissionCatalog.HR.TimeClockPunch, "Record time-clock punches"),
            (PermissionCatalog.HR.OnboardingManage, "Manage employee onboarding"),
            (PermissionCatalog.HR.BenefitsManage, "Manage employee benefits"),

            // Sales
            (PermissionCatalog.Sales.OpportunitiesRead, "View sales opportunities"),
            (PermissionCatalog.Sales.OpportunitiesManage, "Manage sales opportunities"),
            (PermissionCatalog.Sales.QuotesRead, "View quotes"),
            (PermissionCatalog.Sales.QuotesManage, "Manage quotes"),
            (PermissionCatalog.Sales.OrdersRead, "View sales orders"),
            (PermissionCatalog.Sales.OrdersManage, "Manage sales orders"),
            (PermissionCatalog.Sales.ReportsRead, "View sales reports"),

            // CRM
            (PermissionCatalog.CRM.ContactsRead, "View CRM contacts"),
            (PermissionCatalog.CRM.ContactsManage, "Manage CRM contacts"),
            (PermissionCatalog.CRM.LeadsRead, "View leads"),
            (PermissionCatalog.CRM.LeadsManage, "Manage leads"),
            (PermissionCatalog.CRM.CampaignsManage, "Manage marketing campaigns"),

            // Inventory
            (PermissionCatalog.Inventory.ItemsRead, "View inventory items"),
            (PermissionCatalog.Inventory.ItemsManage, "Manage inventory items"),
            (PermissionCatalog.Inventory.StockAdjust, "Adjust stock levels"),
            (PermissionCatalog.Inventory.PurchaseOrdersRead, "View purchase orders"),
            (PermissionCatalog.Inventory.PurchaseOrdersManage, "Manage purchase orders"),

            // LMS
            (PermissionCatalog.LMS.CoursesRead, "View courses"),
            (PermissionCatalog.LMS.CoursesManage, "Manage courses"),
            (PermissionCatalog.LMS.EnrollmentsManage, "Manage course enrollments"),
            (PermissionCatalog.LMS.ReportsRead, "View learning reports"),
        };

        var permissions = definitions.Select(d =>
        {
            var parts = d.Name.Split('.');
            return new Permission
            {
                Id = DeterministicId(d.Name),
                Name = d.Name,
                Description = d.Description,
                Module = parts[0],
                Resource = parts[1],
                Action = parts[2],
                IsSystemPermission = true,
                CreatedAt = SeedTimestamp
            };
        }).ToArray();

        modelBuilder.Entity<Permission>().HasData(permissions);
    }

    /// <summary>
    /// Grants the seeded system permissions to the seeded system roles: Administrator gets
    /// every permission; Manager gets read access everywhere plus the approval/management
    /// actions typically delegated to a department lead; User gets read access plus routine
    /// self-service actions (submitting timesheets, punching the time clock, etc.).
    /// </summary>
    private static void SeedSystemRolePermissions(ModelBuilder modelBuilder)
    {
        var adminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var managerRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var userRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var allPermissionNames = new[]
        {
            PermissionCatalog.Platform.UsersCreate, PermissionCatalog.Platform.UsersRead,
            PermissionCatalog.Platform.UsersUpdate, PermissionCatalog.Platform.UsersDelete,
            PermissionCatalog.Platform.RolesCreate, PermissionCatalog.Platform.RolesRead,
            PermissionCatalog.Platform.RolesUpdate, PermissionCatalog.Platform.RolesDelete,
            PermissionCatalog.Platform.PermissionsRead, PermissionCatalog.Platform.PermissionsAssign,
            PermissionCatalog.Platform.AuditLogsRead, PermissionCatalog.Platform.CompanySettingsUpdate,
            PermissionCatalog.Finance.ReceivablesRead, PermissionCatalog.Finance.ReceivablesManage,
            PermissionCatalog.Finance.PayablesRead, PermissionCatalog.Finance.PayablesManage,
            PermissionCatalog.Finance.PaymentsRead, PermissionCatalog.Finance.PaymentsRecord,
            PermissionCatalog.Finance.PayrollRead, PermissionCatalog.Finance.PayrollRun,
            PermissionCatalog.Finance.PayrollApprove, PermissionCatalog.Finance.ReportsRead,
            PermissionCatalog.Finance.GeneralLedgerRead, PermissionCatalog.Finance.GeneralLedgerManage,
            PermissionCatalog.HR.EmployeesRead, PermissionCatalog.HR.EmployeesManage,
            PermissionCatalog.HR.TimesheetsRead, PermissionCatalog.HR.TimesheetsSubmit,
            PermissionCatalog.HR.TimesheetsApprove, PermissionCatalog.HR.TimeClockPunch,
            PermissionCatalog.HR.OnboardingManage, PermissionCatalog.HR.BenefitsManage,
            PermissionCatalog.Sales.OpportunitiesRead, PermissionCatalog.Sales.OpportunitiesManage,
            PermissionCatalog.Sales.QuotesRead, PermissionCatalog.Sales.QuotesManage,
            PermissionCatalog.Sales.OrdersRead, PermissionCatalog.Sales.OrdersManage,
            PermissionCatalog.Sales.ReportsRead,
            PermissionCatalog.CRM.ContactsRead, PermissionCatalog.CRM.ContactsManage,
            PermissionCatalog.CRM.LeadsRead, PermissionCatalog.CRM.LeadsManage,
            PermissionCatalog.CRM.CampaignsManage,
            PermissionCatalog.Inventory.ItemsRead, PermissionCatalog.Inventory.ItemsManage,
            PermissionCatalog.Inventory.StockAdjust, PermissionCatalog.Inventory.PurchaseOrdersRead,
            PermissionCatalog.Inventory.PurchaseOrdersManage,
            PermissionCatalog.LMS.CoursesRead, PermissionCatalog.LMS.CoursesManage,
            PermissionCatalog.LMS.EnrollmentsManage, PermissionCatalog.LMS.ReportsRead,
        };

        var readOnlyOrSelfServiceForUser = new[]
        {
            PermissionCatalog.Finance.ReceivablesRead, PermissionCatalog.Finance.PayablesRead,
            PermissionCatalog.Finance.PaymentsRead, PermissionCatalog.Finance.PayrollRead,
            PermissionCatalog.Finance.ReportsRead, PermissionCatalog.Finance.GeneralLedgerRead,
            PermissionCatalog.HR.EmployeesRead, PermissionCatalog.HR.TimesheetsRead,
            PermissionCatalog.HR.TimesheetsSubmit, PermissionCatalog.HR.TimeClockPunch,
            PermissionCatalog.Sales.OpportunitiesRead, PermissionCatalog.Sales.QuotesRead,
            PermissionCatalog.Sales.OrdersRead, PermissionCatalog.Sales.ReportsRead,
            PermissionCatalog.CRM.ContactsRead, PermissionCatalog.CRM.LeadsRead,
            PermissionCatalog.Inventory.ItemsRead, PermissionCatalog.Inventory.PurchaseOrdersRead,
            PermissionCatalog.LMS.CoursesRead, PermissionCatalog.LMS.ReportsRead,
            PermissionCatalog.Platform.RolesRead, PermissionCatalog.Platform.PermissionsRead,
        };

        var managerPermissions = allPermissionNames.Except(new[]
        {
            PermissionCatalog.Platform.UsersDelete, PermissionCatalog.Platform.RolesDelete,
            PermissionCatalog.Platform.CompanySettingsUpdate,
        }).ToArray();

        var rolePermissions = new List<RolePermission>();
        rolePermissions.AddRange(allPermissionNames.Select(name => new RolePermission
        {
            RoleId = adminRoleId,
            PermissionId = DeterministicId(name),
            AssignedAt = SeedTimestamp
        }));
        rolePermissions.AddRange(managerPermissions.Select(name => new RolePermission
        {
            RoleId = managerRoleId,
            PermissionId = DeterministicId(name),
            AssignedAt = SeedTimestamp
        }));
        rolePermissions.AddRange(readOnlyOrSelfServiceForUser.Select(name => new RolePermission
        {
            RoleId = userRoleId,
            PermissionId = DeterministicId(name),
            AssignedAt = SeedTimestamp
        }));

        modelBuilder.Entity<RolePermission>().HasData(rolePermissions);
    }

    /// <summary>
    /// The demo tenant/company id used by the shell's default login flow (must match
    /// <c>AuthenticationService.DefaultCompanyId</c> in the Blazor shell).
    /// </summary>
    private static readonly Guid DemoCompanyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    /// <summary>
    /// Seeds the built-in demo admin account (username <c>admin</c>, password <c>password</c>)
    /// used by the demo/dev login flow. Marked <see cref="User.IsSystemUser"/> so it can never
    /// be deleted from the Users admin UI, guaranteeing the demo tenant always has a way in.
    /// The password hash uses a deterministic salt (see
    /// <see cref="PasswordHasher.HashPasswordForSeedData"/>) so the seed data is stable across
    /// migration regenerations.
    /// </summary>
    private static void SeedDemoAdminUser(ModelBuilder modelBuilder)
    {
        var adminUserId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        var adminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        modelBuilder.Entity<User>().HasData(new User
        {
            Id = adminUserId,
            CompanyId = DemoCompanyId,
            Username = "admin",
            Email = "admin@businessasusual.com",
            FirstName = "Admin",
            LastName = "User",
            PasswordHash = PasswordHasher.HashPasswordForSeedData("password", "BusinessAsUsual.Platform.DemoAdminSeedSalt"),
            MustChangePassword = false,
            IsActive = true,
            EmailConfirmed = true,
            IsSystemUser = true,
            CreatedAt = SeedTimestamp
        });

        modelBuilder.Entity<UserRole>().HasData(new UserRole
        {
            UserId = adminUserId,
            RoleId = adminRoleId,
            AssignedAt = SeedTimestamp
        });
    }
}
