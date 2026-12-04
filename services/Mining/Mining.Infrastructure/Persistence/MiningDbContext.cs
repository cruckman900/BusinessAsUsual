using Mining.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Mining.Infrastructure.Persistence;

/// <summary>
/// Mining database context (provider-agnostic base). Concrete provider-specific
/// subclasses (<see cref="MiningSqliteDbContext"/>, <see cref="MiningSqlServerDbContext"/>)
/// carry their own migrations, mirroring the HR module's pattern.
/// </summary>
public abstract class MiningDbContext : DbContext
{
    protected MiningDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<ExtractionSite> ExtractionSites => Set<ExtractionSite>();
    public DbSet<MaterialExtraction> MaterialExtractions => Set<MaterialExtraction>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<SafetyIncident> SafetyIncidents => Set<SafetyIncident>();
    public DbSet<EnvironmentalReading> EnvironmentalReadings => Set<EnvironmentalReading>();
    public DbSet<Permit> Permits => Set<Permit>();
    public DbSet<MiningAuditLogEntry> MiningAuditLogEntries => Set<MiningAuditLogEntry>();
    public DbSet<MaintenanceWorkOrder> MaintenanceWorkOrders => Set<MaintenanceWorkOrder>();
    public DbSet<MaintenancePartUsage> MaintenancePartUsages => Set<MaintenancePartUsage>();
    public DbSet<InspectionRecord> InspectionRecords => Set<InspectionRecord>();
    public DbSet<DowntimeEvent> DowntimeEvents => Set<DowntimeEvent>();
    public DbSet<EquipmentUtilizationReading> EquipmentUtilizationReadings => Set<EquipmentUtilizationReading>();
    public DbSet<ProductionTarget> ProductionTargets => Set<ProductionTarget>();
    public DbSet<ShiftProductionLog> ShiftProductionLogs => Set<ShiftProductionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ExtractionSite>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Code).HasMaxLength(50);
            entity.Property(s => s.Location).HasMaxLength(200);
            entity.Property(s => s.Region).HasMaxLength(100);
            entity.Property(s => s.PrimaryMaterial).HasMaxLength(100);
            entity.Property(s => s.SiteType).IsRequired().HasConversion<string>();
            entity.Property(s => s.Status).IsRequired().HasConversion<string>();
            entity.HasIndex(s => s.CompanyId);
        });

        modelBuilder.Entity<MaterialExtraction>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.MaterialType).IsRequired().HasMaxLength(100);
            entity.Property(m => m.GradeQuality).HasMaxLength(100);
            entity.Property(m => m.Status).IsRequired().HasConversion<string>();

            entity.HasOne(m => m.ExtractionSite)
                  .WithMany(s => s.Extractions)
                  .HasForeignKey(m => m.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(m => m.CompanyId);
            entity.HasIndex(m => m.Status);
        });

        modelBuilder.Entity<ProductionTarget>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.MaterialType).IsRequired().HasMaxLength(100);
            entity.Property(t => t.PeriodType).IsRequired().HasConversion<string>();

            entity.HasOne(t => t.ExtractionSite)
                  .WithMany(s => s.ProductionTargets)
                  .HasForeignKey(t => t.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(t => t.CompanyId);
            entity.HasIndex(t => t.PeriodStartUtc);
        });

        modelBuilder.Entity<ShiftProductionLog>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.CrewName).IsRequired().HasMaxLength(100);
            entity.Property(l => l.MaterialType).IsRequired().HasMaxLength(100);
            entity.Property(l => l.GradeQuality).HasMaxLength(100);
            entity.Property(l => l.Notes).HasMaxLength(2000);
            entity.Property(l => l.ShiftType).IsRequired().HasConversion<string>();
            entity.Ignore(l => l.YieldRecoveryRatePercent);

            entity.HasOne(l => l.ExtractionSite)
                  .WithMany(s => s.ShiftProductionLogs)
                  .HasForeignKey(l => l.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.Cascade);

            // NoAction (not SetNull) to avoid SQL Server's "multiple cascade paths" error:
            // ShiftProductionLog already cascades from ExtractionSite directly, and
            // MaterialExtraction itself cascades from ExtractionSite, so a second
            // cascading/SetNull action here would create a second path into the same
            // ExtractionSite table, which SQL Server rejects at schema-creation time.
            entity.HasOne(l => l.MaterialExtraction)
                  .WithMany()
                  .HasForeignKey(l => l.MaterialExtractionId)
                  .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(l => l.CompanyId);
            entity.HasIndex(l => l.ShiftDate);
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.AssetTag).HasMaxLength(50);
            entity.Property(e => e.Manufacturer).HasMaxLength(100);
            entity.Property(e => e.Model).HasMaxLength(100);
            entity.Property(e => e.EquipmentType).IsRequired().HasConversion<string>();
            entity.Property(e => e.Status).IsRequired().HasConversion<string>();

            entity.HasOne(e => e.ExtractionSite)
                  .WithMany(s => s.Equipment)
                  .HasForeignKey(e => e.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => e.CompanyId);
        });

        modelBuilder.Entity<SafetyIncident>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Title).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Description).HasMaxLength(2000);
            entity.Property(i => i.Severity).IsRequired().HasConversion<string>();
            entity.Property(i => i.Status).IsRequired().HasConversion<string>();

            entity.HasOne(i => i.ExtractionSite)
                  .WithMany(s => s.SafetyIncidents)
                  .HasForeignKey(i => i.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.Cascade);

            // NoAction (not SetNull) to avoid SQL Server's "multiple cascade paths" error:
            // SafetyIncident already cascades from ExtractionSite directly, and Equipment
            // itself cascades/SetNulls from ExtractionSite, so a second cascading/SetNull
            // action here would create a second path into the same ExtractionSites table,
            // which SQL Server rejects at schema-creation time.
            entity.HasOne(i => i.Equipment)
                  .WithMany()
                  .HasForeignKey(i => i.EquipmentId)
                  .OnDelete(DeleteBehavior.NoAction);

            entity.HasIndex(i => i.CompanyId);
            entity.HasIndex(i => i.Severity);

            entity.Property(i => i.RegulatoryClassification).IsRequired().HasConversion<string>();
            entity.Property(i => i.RegulatoryReportNumber).HasMaxLength(100);
        });

        modelBuilder.Entity<EnvironmentalReading>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Unit).IsRequired().HasMaxLength(20);
            entity.Property(r => r.Notes).HasMaxLength(2000);
            entity.Property(r => r.RecordedBy).HasMaxLength(100);
            entity.Property(r => r.ReadingType).IsRequired().HasConversion<string>();

            entity.HasOne(r => r.ExtractionSite)
                  .WithMany(s => s.EnvironmentalReadings)
                  .HasForeignKey(r => r.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => r.CompanyId);
            entity.HasIndex(r => r.IsExceedance);
        });

        modelBuilder.Entity<Permit>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.PermitNumber).HasMaxLength(100);
            entity.Property(p => p.IssuingAuthority).HasMaxLength(200);
            entity.Property(p => p.Notes).HasMaxLength(2000);
            entity.Property(p => p.PermitType).IsRequired().HasConversion<string>();
            entity.Property(p => p.Status).IsRequired().HasConversion<string>();

            entity.HasOne(p => p.ExtractionSite)
                  .WithMany(s => s.Permits)
                  .HasForeignKey(p => p.ExtractionSiteId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(p => p.CompanyId);
            entity.HasIndex(p => p.ExpirationDate);
        });

        modelBuilder.Entity<MiningAuditLogEntry>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.EntityType).IsRequired().HasMaxLength(100);
            entity.Property(a => a.Action).IsRequired().HasMaxLength(100);
            entity.Property(a => a.PerformedBy).HasMaxLength(100);
            entity.Property(a => a.OldValue).HasMaxLength(2000);
            entity.Property(a => a.NewValue).HasMaxLength(2000);

            entity.HasIndex(a => a.CompanyId);
            entity.HasIndex(a => new { a.EntityType, a.EntityId });
        });

        modelBuilder.Entity<MaintenanceWorkOrder>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Title).IsRequired().HasMaxLength(200);
            entity.Property(w => w.Description).HasMaxLength(2000);
            entity.Property(w => w.PerformedBy).HasMaxLength(100);
            entity.Property(w => w.WorkOrderType).IsRequired().HasConversion<string>();
            entity.Property(w => w.Status).IsRequired().HasConversion<string>();
            entity.Property(w => w.Cost).HasColumnType("decimal(18,2)");

            entity.HasOne(w => w.Equipment)
                  .WithMany()
                  .HasForeignKey(w => w.EquipmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(w => w.PartsUsed)
                  .WithOne(p => p.MaintenanceWorkOrder)
                  .HasForeignKey(p => p.MaintenanceWorkOrderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(w => w.CompanyId);
            entity.HasIndex(w => w.Status);
        });

        modelBuilder.Entity<MaintenancePartUsage>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.PartName).IsRequired().HasMaxLength(200);
            entity.Property(p => p.UnitCost).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<InspectionRecord>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.InspectorName).IsRequired().HasMaxLength(100);
            entity.Property(r => r.ChecklistSummary).HasMaxLength(2000);
            entity.Property(r => r.Notes).HasMaxLength(2000);
            entity.Property(r => r.Result).IsRequired().HasConversion<string>();

            entity.HasOne(r => r.Equipment)
                  .WithMany()
                  .HasForeignKey(r => r.EquipmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => r.CompanyId);
            entity.HasIndex(r => r.EquipmentId);
        });

        modelBuilder.Entity<DowntimeEvent>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Reason).IsRequired().HasMaxLength(500);

            entity.HasOne(d => d.Equipment)
                  .WithMany()
                  .HasForeignKey(d => d.EquipmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(d => d.CompanyId);
            entity.HasIndex(d => d.EquipmentId);
        });

        modelBuilder.Entity<EquipmentUtilizationReading>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.RecordedBy).HasMaxLength(100);
            entity.Property(u => u.MetricType).IsRequired().HasConversion<string>();

            entity.HasOne(u => u.Equipment)
                  .WithMany()
                  .HasForeignKey(u => u.EquipmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(u => u.CompanyId);
            entity.HasIndex(u => u.EquipmentId);
        });
    }
}
