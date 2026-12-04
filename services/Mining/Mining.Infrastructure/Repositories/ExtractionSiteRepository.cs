using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class ExtractionSiteRepository : IExtractionSiteRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public ExtractionSiteRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<ExtractionSite>> GetAllAsync()
    {
        return await _context.ExtractionSites
            .Where(s => s.CompanyId == _tenantContext.CompanyId)
            .Include(s => s.Equipment)
            .Include(s => s.SafetyIncidents)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<ExtractionSite?> GetByIdAsync(Guid id)
    {
        return await _context.ExtractionSites
            .Where(s => s.CompanyId == _tenantContext.CompanyId)
            .Include(s => s.Equipment)
            .Include(s => s.SafetyIncidents)
            .Include(s => s.Extractions)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ExtractionSite> CreateAsync(ExtractionSite site)
    {
        site.CompanyId = _tenantContext.CompanyId;
        _context.ExtractionSites.Add(site);
        await _context.SaveChangesAsync();
        return site;
    }

    public async Task<ExtractionSite> UpdateAsync(ExtractionSite site)
    {
        var exists = await _context.ExtractionSites
            .AsNoTracking()
            .AnyAsync(s => s.Id == site.Id && s.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Extraction site {site.Id} not found or access denied.");

        _context.ExtractionSites.Update(site);
        await _context.SaveChangesAsync();
        return site;
    }

    public async Task DeleteAsync(Guid id)
    {
        var site = await _context.ExtractionSites
            .FirstOrDefaultAsync(s => s.Id == id && s.CompanyId == _tenantContext.CompanyId);

        if (site != null)
        {
            _context.ExtractionSites.Remove(site);
            await _context.SaveChangesAsync();
        }
    }
}
