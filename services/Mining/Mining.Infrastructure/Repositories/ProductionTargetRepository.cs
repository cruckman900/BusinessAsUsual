using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class ProductionTargetRepository : IProductionTargetRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public ProductionTargetRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<ProductionTarget>> GetAllAsync()
    {
        return await _context.ProductionTargets
            .Where(t => t.CompanyId == _tenantContext.CompanyId)
            .Include(t => t.ExtractionSite)
            .OrderByDescending(t => t.PeriodStartUtc)
            .ToListAsync();
    }

    public async Task<ProductionTarget?> GetByIdAsync(Guid id)
    {
        return await _context.ProductionTargets
            .Where(t => t.CompanyId == _tenantContext.CompanyId)
            .Include(t => t.ExtractionSite)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<IEnumerable<ProductionTarget>> GetBySiteIdAsync(Guid extractionSiteId)
    {
        return await _context.ProductionTargets
            .Where(t => t.CompanyId == _tenantContext.CompanyId && t.ExtractionSiteId == extractionSiteId)
            .Include(t => t.ExtractionSite)
            .OrderByDescending(t => t.PeriodStartUtc)
            .ToListAsync();
    }

    public async Task<ProductionTarget> CreateAsync(ProductionTarget target)
    {
        target.CompanyId = _tenantContext.CompanyId;
        _context.ProductionTargets.Add(target);
        await _context.SaveChangesAsync();
        return target;
    }

    public async Task<ProductionTarget> UpdateAsync(ProductionTarget target)
    {
        var exists = await _context.ProductionTargets
            .AsNoTracking()
            .AnyAsync(t => t.Id == target.Id && t.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Production target {target.Id} not found or access denied.");

        _context.ProductionTargets.Update(target);
        await _context.SaveChangesAsync();
        return target;
    }

    public async Task DeleteAsync(Guid id)
    {
        var target = await _context.ProductionTargets
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == _tenantContext.CompanyId);

        if (target != null)
        {
            _context.ProductionTargets.Remove(target);
            await _context.SaveChangesAsync();
        }
    }
}
