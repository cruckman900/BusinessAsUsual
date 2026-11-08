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
/// EF-backed implementation of <see cref="IIntegrationService"/>. Every tenant gets the fixed
/// catalog of supported integration types seeded (all disabled) the first time they're
/// requested, so the page always has something to show/toggle. For the built-in demo/test
/// company (<see cref="DemoTenant.CompanyId"/>), a couple of integrations are pre-enabled to
/// better showcase the feature.
/// </summary>
public class IntegrationService : IIntegrationService
{
    private static readonly IReadOnlyList<(string Key, string Name, string Description, string Icon)> Catalog = new List<(string, string, string, string)>
    {
        ("slack", "Slack", "Send notifications to Slack channels", Icons.Material.Filled.Forum),
        ("teams", "Microsoft Teams", "Send notifications to Teams channels", Icons.Material.Filled.Groups),
        ("webhooks", "Webhooks", "Send event payloads to custom endpoints", Icons.Material.Filled.Webhook),
        ("sso", "Single Sign-On (SSO)", "Authenticate users via an external identity provider", Icons.Material.Filled.VpnKey),
        ("rest-api", "REST API", "Programmatic access to platform data", Icons.Material.Filled.Api),
    };

    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenant;

    public IntegrationService(PlatformDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task<IEnumerable<IntegrationDto>> GetIntegrationsAsync()
    {
        await SeedCatalogIfNeededAsync();

        var connections = await _db.IntegrationConnections
            .Where(i => i.CompanyId == _tenant.CompanyId)
            .OrderBy(i => i.Name)
            .ToListAsync();

        return connections.Select(ToDto);
    }

    public async Task<IntegrationDto> SetEnabledAsync(string key, bool isEnabled)
    {
        var connection = await _db.IntegrationConnections
            .FirstOrDefaultAsync(i => i.CompanyId == _tenant.CompanyId && i.Key == key);

        if (connection is null)
        {
            throw new InvalidOperationException($"Unknown integration key '{key}'.");
        }

        connection.IsEnabled = isEnabled;
        connection.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ToDto(connection);
    }

    private static IntegrationDto ToDto(IntegrationConnection c) => new()
    {
        Key = c.Key,
        Name = c.Name,
        Description = c.Description ?? string.Empty,
        Icon = c.Icon ?? Icons.Material.Filled.Extension,
        IsEnabled = c.IsEnabled
    };

    /// <summary>
    /// Seeds the fixed integration catalog for the current tenant the first time it's accessed.
    /// The demo/test company gets Webhooks and the REST API pre-enabled; all other tenants
    /// (real and new) start with every integration disabled until explicitly connected.
    /// </summary>
    private async Task SeedCatalogIfNeededAsync()
    {
        var hasData = await _db.IntegrationConnections.AnyAsync(i => i.CompanyId == _tenant.CompanyId);
        if (hasData)
        {
            return;
        }

        var isDemoCompany = _tenant.CompanyId == DemoTenant.CompanyId;

        _db.IntegrationConnections.AddRange(Catalog.Select(c => new IntegrationConnection
        {
            CompanyId = _tenant.CompanyId,
            Key = c.Key,
            Name = c.Name,
            Description = c.Description,
            Icon = c.Icon,
            IsEnabled = isDemoCompany && (c.Key == "webhooks" || c.Key == "rest-api")
        }));

        await _db.SaveChangesAsync();
    }
}
