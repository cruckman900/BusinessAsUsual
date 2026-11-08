using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Infrastructure.SeedData;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Platform.Application.DTOs;
using Platform.Application.Interfaces;
using Platform.Domain.Entities;
using Platform.Infrastructure.Data;

namespace Platform.Infrastructure.Services;

/// <summary>
/// EF-backed implementation of <see cref="IReportingService"/>. Report definitions themselves
/// are a fixed catalog (not tenant data), but each tenant's "last generated"/"scheduled" state is
/// persisted per-tenant in <see cref="PlatformDbContext.ReportRuns"/>. For the built-in demo/test
/// company (<see cref="DemoTenant.CompanyId"/>), the catalog is auto-seeded with realistic sample
/// run history the first time it's requested, so the test company scenario always has rich data
/// to show without requiring a real tenant to have generated anything yet.
/// </summary>
public class ReportingService : IReportingService
{
    private static readonly IReadOnlyList<(string Key, string Name, string Description, string Category, string Icon)> Catalog = new List<(string, string, string, string, string)>
    {
        ("user-activity", "User Activity", "Login and usage trends across all users", "Users", Icons.Material.Filled.People),
        ("role-assignment-summary", "Role Assignment Summary", "Breakdown of users by role", "Roles", Icons.Material.Filled.AdminPanelSettings),
        ("audit-trail", "Audit Trail", "System and security events over time", "Audit", Icons.Material.Filled.History),
        ("notification-delivery", "Notification Delivery", "Notification send/read rates", "Notifications", Icons.Material.Filled.Notifications),
        ("import-summary", "Import Summary", "Batch import success/failure rates", "Data Import", Icons.Material.Filled.Upload),
    };

    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenant;

    public ReportingService(PlatformDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<IEnumerable<ReportDto>> GetReportsAsync()
    {
        await SeedDemoDataIfNeededAsync();

        var runs = await _db.ReportRuns
            .Where(r => r.CompanyId == _tenant.CompanyId)
            .ToDictionaryAsync(r => r.ReportKey);

        return Catalog.Select(c => new ReportDto
        {
            Key = c.Key,
            Name = c.Name,
            Description = c.Description,
            Category = c.Category,
            Icon = c.Icon,
            IsScheduled = runs.TryGetValue(c.Key, out var run) && run.IsScheduled,
            LastGenerated = runs.TryGetValue(c.Key, out var r2) ? r2.LastGeneratedAt : null
        });
    }

    public async Task<ReportDto> GenerateReportAsync(string key)
    {
        var definition = Catalog.FirstOrDefault(c => c.Key == key);
        if (definition.Key is null)
        {
            throw new InvalidOperationException($"Unknown report key '{key}'.");
        }

        var run = await _db.ReportRuns.FirstOrDefaultAsync(r => r.CompanyId == _tenant.CompanyId && r.ReportKey == key);
        if (run is null)
        {
            run = new ReportRun { CompanyId = _tenant.CompanyId, ReportKey = key };
            _db.ReportRuns.Add(run);
        }

        run.LastGeneratedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return new ReportDto
        {
            Key = definition.Key,
            Name = definition.Name,
            Description = definition.Description,
            Category = definition.Category,
            Icon = definition.Icon,
            IsScheduled = run.IsScheduled,
            LastGenerated = run.LastGeneratedAt
        };
    }

    /// <summary>
    /// Auto-seeds realistic sample report run history for the built-in demo/test company the
    /// first time it's requested, so the "test company" scenario shows populated data out of the
    /// box. Real tenants are left untouched (they simply show "never generated" until a user
    /// actually generates a report).
    /// </summary>
    private async Task SeedDemoDataIfNeededAsync()
    {
        if (_tenant.CompanyId != DemoTenant.CompanyId)
        {
            return;
        }

        var hasData = await _db.ReportRuns.AnyAsync(r => r.CompanyId == _tenant.CompanyId);
        if (hasData)
        {
            return;
        }

        var now = DateTime.UtcNow;
        _db.ReportRuns.AddRange(
            new ReportRun { CompanyId = _tenant.CompanyId, ReportKey = "user-activity", IsScheduled = true, LastGeneratedAt = now.AddHours(-2) },
            new ReportRun { CompanyId = _tenant.CompanyId, ReportKey = "role-assignment-summary", IsScheduled = false, LastGeneratedAt = now.AddDays(-1) },
            new ReportRun { CompanyId = _tenant.CompanyId, ReportKey = "audit-trail", IsScheduled = true, LastGeneratedAt = now.AddHours(-6) },
            new ReportRun { CompanyId = _tenant.CompanyId, ReportKey = "notification-delivery", IsScheduled = false, LastGeneratedAt = now.AddDays(-3) },
            new ReportRun { CompanyId = _tenant.CompanyId, ReportKey = "import-summary", IsScheduled = false, LastGeneratedAt = now.AddDays(-5) }
        );

        await _db.SaveChangesAsync();
    }
}
