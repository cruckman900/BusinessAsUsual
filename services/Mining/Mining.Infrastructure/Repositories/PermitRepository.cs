using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class PermitRepository : IPermitRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public PermitRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<Permit>> GetAllAsync()
    {
        return await _context.Permits
            .Where(p => p.CompanyId == _tenantContext.CompanyId)
            .Include(p => p.ExtractionSite)
            .OrderBy(p => p.ExpirationDate)
            .ToListAsync();
    }

    public async Task<Permit?> GetByIdAsync(Guid id)
    {
        return await _context.Permits
            .Where(p => p.CompanyId == _tenantContext.CompanyId)
            .Include(p => p.ExtractionSite)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Permit> CreateAsync(Permit permit)
    {
        permit.CompanyId = _tenantContext.CompanyId;
        _context.Permits.Add(permit);
        await _context.SaveChangesAsync();
        return permit;
    }

    public async Task<Permit> UpdateAsync(Permit permit)
    {
        var exists = await _context.Permits
            .AsNoTracking()
            .AnyAsync(p => p.Id == permit.Id && p.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Permit {permit.Id} not found or access denied.");

        _context.Permits.Update(permit);
        await _context.SaveChangesAsync();
        return permit;
    }

    public async Task DeleteAsync(Guid id)
    {
        var permit = await _context.Permits
            .FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == _tenantContext.CompanyId);

        if (permit != null)
        {
            _context.Permits.Remove(permit);
            await _context.SaveChangesAsync();
        }
    }
}
