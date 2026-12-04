using BusinessAsUsual.Infrastructure.SeedData;
using Mining.Domain.Entities;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Mining.API.Seeding;

/// <summary>
/// Category 3 (Production &amp; Yield Analytics) seed data for the Mining module: production
/// targets vs. actuals, and shift-based production logs (which also carry the yield/recovery
/// rate fields). Split into its own partial-class file so it can be added/backfilled
/// independently of the original <see cref="MiningSeeder"/> seed pass.
/// </summary>
public partial class MiningSeeder
{
    /// <summary>
    /// Backfills Category 3 data for an already-seeded database by resolving the demo sites
    /// that were created during the original seed pass.
    /// </summary>
    private async Task SeedProductionAnalyticsAsync()
    {
        var context = _context;

        if (await context.ProductionTargets.AnyAsync() || await context.ShiftProductionLogs.AnyAsync())
        {
            return; // Already seeded
        }

        var demoCompanyId = DemoTenant.CompanyId;

        var copperRidge = await context.ExtractionSites
            .FirstOrDefaultAsync(s => s.CompanyId == demoCompanyId && s.Code == "CR-01");
        var ironHollow = await context.ExtractionSites
            .FirstOrDefaultAsync(s => s.CompanyId == demoCompanyId && s.Code == "IH-02");

        if (copperRidge == null || ironHollow == null)
        {
            return; // Demo sites not present; nothing to backfill against
        }

        await SeedProductionAnalyticsAsync(copperRidge.Id, ironHollow.Id);
    }

    /// <summary>
    /// Creates Category 3 demo records (production targets and shift production logs) for the
    /// given Copper Ridge / Iron Hollow extraction sites.
    /// </summary>
    private async Task SeedProductionAnalyticsAsync(Guid copperRidgeId, Guid ironHollowId)
    {
        var context = _context;

        if (await context.ProductionTargets.AnyAsync() || await context.ShiftProductionLogs.AnyAsync())
        {
            return; // Already seeded
        }

        var demoCompanyId = DemoTenant.CompanyId;
        var now = DateTime.UtcNow;
        var today = now.Date;

        var productionTargets = new[]
        {
            new ProductionTarget
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ExtractionSiteId = copperRidgeId,
                MaterialType = "Copper Ore",
                PeriodType = ProductionTargetPeriodType.Daily,
                PeriodStartUtc = today,
                TargetTons = 900,
                CreatedAt = now
            },
            new ProductionTarget
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ExtractionSiteId = copperRidgeId,
                MaterialType = "Copper Ore",
                PeriodType = ProductionTargetPeriodType.Weekly,
                PeriodStartUtc = today.AddDays(-(int)today.DayOfWeek),
                TargetTons = 6_000,
                CreatedAt = now
            },
            new ProductionTarget
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ExtractionSiteId = copperRidgeId,
                MaterialType = "Copper Ore",
                PeriodType = ProductionTargetPeriodType.Monthly,
                PeriodStartUtc = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                TargetTons = 26_000,
                CreatedAt = now
            },
            new ProductionTarget
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ExtractionSiteId = ironHollowId,
                MaterialType = "Iron Ore",
                PeriodType = ProductionTargetPeriodType.Daily,
                PeriodStartUtc = today,
                TargetTons = 1_100,
                CreatedAt = now
            },
            new ProductionTarget
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ExtractionSiteId = ironHollowId,
                MaterialType = "Iron Ore",
                PeriodType = ProductionTargetPeriodType.Weekly,
                PeriodStartUtc = today.AddDays(-(int)today.DayOfWeek),
                TargetTons = 7_500,
                CreatedAt = now
            },
            new ProductionTarget
            {
                Id = Guid.NewGuid(),
                CompanyId = demoCompanyId,
                ExtractionSiteId = ironHollowId,
                MaterialType = "Iron Ore",
                PeriodType = ProductionTargetPeriodType.Monthly,
                PeriodStartUtc = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                TargetTons = 32_000,
                CreatedAt = now
            }
        };

        context.ProductionTargets.AddRange(productionTargets);

        // Generate a week's worth of shift logs per site so the Production Analytics "tons by
        // shift date" trend chart has enough distinct dates to render an actual line (two
        // shifts/day, with slight day-to-day variation in tonnage/grade).
        var shiftLogs = new List<ShiftProductionLog>();
        var random = new Random(20240601); // fixed seed for stable/reproducible demo data

        var copperRidgeCrews = new[] { "Crew Alpha", "Crew Bravo" };
        var ironHollowCrews = new[] { "Crew Charlie", "Crew Delta", "Crew Echo" };

        for (var dayOffset = 6; dayOffset >= 0; dayOffset--)
        {
            var shiftDate = today.AddDays(-dayOffset);

            // Copper Ridge: Day + Night shift
            var crBaseRaw = 400 + random.Next(-40, 60);
            AddShiftLog(shiftLogs, demoCompanyId, copperRidgeId, shiftDate, ShiftType.Day,
                copperRidgeCrews[dayOffset % copperRidgeCrews.Length], "Copper Ore",
                crBaseRaw, crBaseRaw - random.Next(10, 25), crBaseRaw - random.Next(40, 70),
                $"{1.0 + random.NextDouble() * 0.4:F1}% Cu", now.AddDays(-dayOffset));

            var crNightRaw = 370 + random.Next(-30, 50);
            AddShiftLog(shiftLogs, demoCompanyId, copperRidgeId, shiftDate, ShiftType.Night,
                copperRidgeCrews[(dayOffset + 1) % copperRidgeCrews.Length], "Copper Ore",
                crNightRaw, crNightRaw - random.Next(10, 25), crNightRaw - random.Next(40, 70),
                $"{1.0 + random.NextDouble() * 0.4:F1}% Cu", now.AddDays(-dayOffset).AddHours(12));

            // Iron Hollow: Day + Swing shift
            var ihDayRaw = 540 + random.Next(-40, 60);
            AddShiftLog(shiftLogs, demoCompanyId, ironHollowId, shiftDate, ShiftType.Day,
                ironHollowCrews[dayOffset % ironHollowCrews.Length], "Iron Ore",
                ihDayRaw, ihDayRaw - random.Next(15, 30), ihDayRaw - random.Next(40, 80),
                $"{59 + random.Next(0, 4)}% Fe", now.AddDays(-dayOffset));

            var ihSwingRaw = 500 + random.Next(-40, 60);
            AddShiftLog(shiftLogs, demoCompanyId, ironHollowId, shiftDate, ShiftType.Swing,
                ironHollowCrews[(dayOffset + 1) % ironHollowCrews.Length], "Iron Ore",
                ihSwingRaw, ihSwingRaw - random.Next(15, 30), ihSwingRaw - random.Next(40, 80),
                $"{59 + random.Next(0, 4)}% Fe", now.AddDays(-dayOffset).AddHours(8));
        }

        context.ShiftProductionLogs.AddRange(shiftLogs);

        await context.SaveChangesAsync();

        Console.WriteLine($"✓ Seeded Mining Production Analytics data: {productionTargets.Length} production targets, {shiftLogs.Count} shift production logs");
    }

    private static void AddShiftLog(
        List<ShiftProductionLog> logs,
        Guid companyId,
        Guid extractionSiteId,
        DateTime shiftDate,
        ShiftType shiftType,
        string crewName,
        string materialType,
        double quantityTons,
        double processedTons,
        double saleableTons,
        string gradeQuality,
        DateTime loggedAtUtc)
    {
        logs.Add(new ShiftProductionLog
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            ExtractionSiteId = extractionSiteId,
            ShiftDate = shiftDate,
            ShiftType = shiftType,
            CrewName = crewName,
            MaterialType = materialType,
            QuantityTons = quantityTons,
            ProcessedTons = processedTons,
            SaleableTons = saleableTons,
            GradeQuality = gradeQuality,
            LoggedAtUtc = loggedAtUtc,
            CreatedAt = DateTime.UtcNow
        });
    }
}
