using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class SafetyIncidentRepository : ISafetyIncidentRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public SafetyIncidentRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<SafetyIncident>> GetAllAsync()
    {
        return await _context.SafetyIncidents
            .Where(i => i.CompanyId == _tenantContext.CompanyId)
            .Include(i => i.ExtractionSite)
            .Include(i => i.Equipment)
            .OrderByDescending(i => i.ReportedAtUtc)
            .ToListAsync();
    }

    public async Task<SafetyIncident?> GetByIdAsync(Guid id)
    {
        return await _context.SafetyIncidents
            .Where(i => i.CompanyId == _tenantContext.CompanyId)
            .Include(i => i.ExtractionSite)
            .Include(i => i.Equipment)
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<SafetyIncident> CreateAsync(SafetyIncident incident)
    {
        incident.CompanyId = _tenantContext.CompanyId;
        _context.SafetyIncidents.Add(incident);
        await _context.SaveChangesAsync();
        return incident;
    }

    public async Task<SafetyIncident> UpdateAsync(SafetyIncident incident)
    {
        var exists = await _context.SafetyIncidents
            .AsNoTracking()
            .AnyAsync(i => i.Id == incident.Id && i.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Safety incident {incident.Id} not found or access denied.");

        _context.SafetyIncidents.Update(incident);
        await _context.SaveChangesAsync();
        return incident;
    }

    public async Task DeleteAsync(Guid id)
    {
        var incident = await _context.SafetyIncidents
            .FirstOrDefaultAsync(i => i.Id == id && i.CompanyId == _tenantContext.CompanyId);

        if (incident != null)
        {
            _context.SafetyIncidents.Remove(incident);
            await _context.SaveChangesAsync();
        }
    }
}
