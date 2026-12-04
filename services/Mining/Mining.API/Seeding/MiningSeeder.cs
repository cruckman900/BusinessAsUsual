using BusinessAsUsual.Infrastructure.SeedData;
using Mining.Domain.Entities;
using Mining.Infrastructure.Persistence;

namespace Mining.API.Seeding;

/// <summary>
/// Dev/demo-only seed data for the Mining module. Follows the same instantiable-seeder
/// shape as HR.API.Seeding.HRSeeder.
/// </summary>
public partial class MiningSeeder : IModuleSeeder<MiningDbContext>
{
    private readonly MiningDbContext _context;

    public MiningSeeder(MiningDbContext context)
    {
        _context = context;
    }

    Task IModuleSeeder<MiningDbContext>.SeedAsync(MiningDbContext context) => SeedAsync();

    public async Task SeedAsync()
    {
        var context = _context;
        if (context.ExtractionSites.Any())
        {
            // Category 3 (Production & Yield Analytics) may have been added after the initial
            // seed ran; backfill it independently so existing demo databases pick it up without
            // a full tenant reset.
            await SeedProductionAnalyticsAsync();
            return;
        }

        var demoCompanyId = DemoTenant.CompanyId;

        var copperRidgeId = Guid.NewGuid();
        var ironHollowId = Guid.NewGuid();

        var copperRidge = new ExtractionSite
        {
            Id = copperRidgeId,
            CompanyId = demoCompanyId,
            Name = "Copper Ridge Open Pit",
            Code = "CR-01",
            SiteType = SiteType.OpenPit,
            Status = SiteStatus.Active,
            Location = "Bisbee, AZ",
            Region = "Southwest",
            PrimaryMaterial = "Copper",
            EstimatedReserveTons = 4_500_000,
            OpenedDate = DateTime.UtcNow.AddYears(-8),
            CreatedAt = DateTime.UtcNow
        };

        var ironHollow = new ExtractionSite
        {
            Id = ironHollowId,
            CompanyId = demoCompanyId,
            Name = "Iron Hollow Underground",
            Code = "IH-02",
            SiteType = SiteType.Underground,
            Status = SiteStatus.Active,
            Location = "Hibbing, MN",
            Region = "Midwest",
            PrimaryMaterial = "Iron Ore",
            EstimatedReserveTons = 9_200_000,
            OpenedDate = DateTime.UtcNow.AddYears(-12),
            CreatedAt = DateTime.UtcNow
        };

        context.ExtractionSites.AddRange(copperRidge, ironHollow);
        await context.SaveChangesAsync();

        await SeedProductionAnalyticsAsync(copperRidgeId, ironHollowId);

        var excavator = new Equipment
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = copperRidgeId,
            Name = "Excavator CR-EX-12",
            AssetTag = "EX-12",
            EquipmentType = EquipmentType.Excavator,
            Status = EquipmentStatus.Operational,
            Manufacturer = "Caterpillar",
            Model = "6060",
            LastInspectionDate = DateTime.UtcNow.AddMonths(-2),
            NextInspectionDueDate = DateTime.UtcNow.AddMonths(4),
            CreatedAt = DateTime.UtcNow
        };

        var haulTruck = new Equipment
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = ironHollowId,
            Name = "Haul Truck IH-HT-07",
            AssetTag = "HT-07",
            EquipmentType = EquipmentType.HaulTruck,
            Status = EquipmentStatus.Operational,
            Manufacturer = "Komatsu",
            Model = "930E",
            LastInspectionDate = DateTime.UtcNow.AddMonths(-1),
            NextInspectionDueDate = DateTime.UtcNow.AddMonths(5),
            CreatedAt = DateTime.UtcNow
        };

        context.Equipment.AddRange(excavator, haulTruck);

        var extraction1 = new MaterialExtraction
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = copperRidgeId,
            MaterialType = "Copper Ore",
            QuantityTons = 850,
            GradeQuality = "1.2% Cu",
            Status = MaterialExtractionStatus.Extracted,
            ExtractedAtUtc = DateTime.UtcNow.AddDays(-2),
            CreatedAt = DateTime.UtcNow
        };

        var extraction2 = new MaterialExtraction
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = ironHollowId,
            MaterialType = "Iron Ore",
            QuantityTons = 1_200,
            GradeQuality = "62% Fe",
            Status = MaterialExtractionStatus.ReadyForTransport,
            ExtractedAtUtc = DateTime.UtcNow.AddDays(-4),
            ReadyForTransportAtUtc = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow
        };

        context.MaterialExtractions.AddRange(extraction1, extraction2);

        var incident = new SafetyIncident
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = copperRidgeId,
            EquipmentId = excavator.Id,
            Title = "Hydraulic line failure on excavator",
            Description = "Excavator CR-EX-12 experienced a hydraulic line rupture during routine operation. No injuries reported. Equipment taken out of service pending repair.",
            Severity = IncidentSeverity.High,
            Status = IncidentStatus.Investigating,
            ReportedAtUtc = DateTime.UtcNow.AddHours(-6),
            LogisticsNotified = true,
            CreatedAt = DateTime.UtcNow
        };

        context.SafetyIncidents.Add(incident);

        var airReading = new EnvironmentalReading
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = copperRidgeId,
            ReadingType = EnvironmentalReadingType.AirQuality,
            Value = 38.5,
            Unit = "ug/m3",
            ThresholdValue = 35,
            IsExceedance = true,
            RecordedBy = "Site Monitor",
            RecordedAtUtc = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow
        };

        var waterReading = new EnvironmentalReading
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = ironHollowId,
            ReadingType = EnvironmentalReadingType.WaterDischarge,
            Value = 6.8,
            Unit = "pH",
            ThresholdValue = 9.0,
            IsExceedance = false,
            RecordedBy = "Site Monitor",
            RecordedAtUtc = DateTime.UtcNow.AddDays(-2),
            CreatedAt = DateTime.UtcNow
        };

        context.EnvironmentalReadings.AddRange(airReading, waterReading);

        var airPermit = new Permit
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = copperRidgeId,
            Name = "Copper Ridge Air Quality Permit",
            PermitNumber = "AQ-2021-0456",
            PermitType = PermitType.AirQuality,
            IssuingAuthority = "Arizona Dept. of Environmental Quality",
            IssuedDate = DateTime.UtcNow.AddYears(-2),
            ExpirationDate = DateTime.UtcNow.AddMonths(2),
            Status = PermitStatus.PendingRenewal,
            CreatedAt = DateTime.UtcNow
        };

        var leasePermit = new Permit
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            ExtractionSiteId = ironHollowId,
            Name = "Iron Hollow Mining Lease",
            PermitNumber = "ML-2018-1122",
            PermitType = PermitType.MiningLease,
            IssuingAuthority = "Minnesota DNR",
            IssuedDate = DateTime.UtcNow.AddYears(-6),
            ExpirationDate = DateTime.UtcNow.AddYears(4),
            Status = PermitStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        context.Permits.AddRange(airPermit, leasePermit);

        var completedWorkOrder = new MaintenanceWorkOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = excavator.Id,
            Title = "Hydraulic line replacement",
            Description = "Replaced ruptured hydraulic line and pressure-tested the system following the CR-EX-12 safety incident.",
            WorkOrderType = MaintenanceWorkOrderType.Unscheduled,
            Status = MaintenanceWorkOrderStatus.Completed,
            OpenedDate = DateTime.UtcNow.AddHours(-5),
            CompletedDate = DateTime.UtcNow.AddHours(-1),
            LaborHours = 4.5,
            Cost = 1850.00m,
            PerformedBy = "Mobile Equipment Services Inc.",
            CreatedAt = DateTime.UtcNow
        };
        completedWorkOrder.PartsUsed.Add(new MaintenancePartUsage
        {
            Id = Guid.NewGuid(),
            MaintenanceWorkOrderId = completedWorkOrder.Id,
            PartName = "Hydraulic hose assembly",
            QuantityUsed = 2,
            UnitCost = 275.00m
        });

        var openWorkOrder = new MaintenanceWorkOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = haulTruck.Id,
            Title = "250-hour scheduled service",
            Description = "Routine 250-hour inspection and fluid/filter change.",
            WorkOrderType = MaintenanceWorkOrderType.Scheduled,
            Status = MaintenanceWorkOrderStatus.Open,
            OpenedDate = DateTime.UtcNow.AddDays(-1),
            LaborHours = 0,
            Cost = 0,
            CreatedAt = DateTime.UtcNow
        };

        context.MaintenanceWorkOrders.AddRange(completedWorkOrder, openWorkOrder);

        var passInspection = new InspectionRecord
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = haulTruck.Id,
            InspectorName = "J. Alvarez",
            InspectionDate = DateTime.UtcNow.AddMonths(-1),
            Result = InspectionResult.Pass,
            ChecklistSummary = "Brakes, tires, fluids, lights all within spec.",
            NextInspectionDueDate = DateTime.UtcNow.AddMonths(5),
            CreatedAt = DateTime.UtcNow
        };

        var failInspection = new InspectionRecord
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = excavator.Id,
            InspectorName = "T. Nakamura",
            InspectionDate = DateTime.UtcNow.AddHours(-6),
            Result = InspectionResult.Fail,
            ChecklistSummary = "Hydraulic system failed pressure test.",
            Notes = "Equipment pulled from service for repair; see related maintenance work order.",
            NextInspectionDueDate = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        };

        context.InspectionRecords.AddRange(passInspection, failInspection);

        var resolvedDowntime = new DowntimeEvent
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = excavator.Id,
            MaintenanceWorkOrderId = completedWorkOrder.Id,
            Reason = "Hydraulic line failure",
            StartedAtUtc = DateTime.UtcNow.AddHours(-6),
            EndedAtUtc = DateTime.UtcNow.AddHours(-1),
            CreatedAt = DateTime.UtcNow
        };

        var priorDowntime = new DowntimeEvent
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = excavator.Id,
            Reason = "Scheduled filter replacement",
            StartedAtUtc = DateTime.UtcNow.AddMonths(-3),
            EndedAtUtc = DateTime.UtcNow.AddMonths(-3).AddHours(2),
            CreatedAt = DateTime.UtcNow
        };

        context.DowntimeEvents.AddRange(resolvedDowntime, priorDowntime);

        var excavatorEngineHours = new EquipmentUtilizationReading
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = excavator.Id,
            MetricType = UtilizationMetricType.EngineHours,
            Value = 4820,
            RecordedAtUtc = DateTime.UtcNow.AddDays(-1),
            RecordedBy = "Site Monitor",
            CreatedAt = DateTime.UtcNow
        };

        var haulTruckOdometer = new EquipmentUtilizationReading
        {
            Id = Guid.NewGuid(),
            CompanyId = demoCompanyId,
            EquipmentId = haulTruck.Id,
            MetricType = UtilizationMetricType.Odometer,
            Value = 31500,
            RecordedAtUtc = DateTime.UtcNow.AddDays(-1),
            RecordedBy = "Site Monitor",
            CreatedAt = DateTime.UtcNow
        };

        context.EquipmentUtilizationReadings.AddRange(excavatorEngineHours, haulTruckOdometer);

        await context.SaveChangesAsync();
    }
}
