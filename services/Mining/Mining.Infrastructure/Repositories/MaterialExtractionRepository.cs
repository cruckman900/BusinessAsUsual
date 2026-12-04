using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class MaterialExtractionRepository : IMaterialExtractionRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public MaterialExtractionRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<MaterialExtraction>> GetAllAsync()
    {
        return await _context.MaterialExtractions
            .Where(m => m.CompanyId == _tenantContext.CompanyId)
            .Include(m => m.ExtractionSite)
            .OrderByDescending(m => m.ExtractedAtUtc)
            .ToListAsync();
    }

    public async Task<MaterialExtraction?> GetByIdAsync(Guid id)
    {
        return await _context.MaterialExtractions
            .Where(m => m.CompanyId == _tenantContext.CompanyId)
            .Include(m => m.ExtractionSite)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<MaterialExtraction> CreateAsync(MaterialExtraction extraction)
    {
        extraction.CompanyId = _tenantContext.CompanyId;
        _context.MaterialExtractions.Add(extraction);
        await _context.SaveChangesAsync();
        return extraction;
    }

    public async Task<MaterialExtraction> UpdateAsync(MaterialExtraction extraction)
    {
        var exists = await _context.MaterialExtractions
            .AsNoTracking()
            .AnyAsync(m => m.Id == extraction.Id && m.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Material extraction {extraction.Id} not found or access denied.");

        _context.MaterialExtractions.Update(extraction);
        await _context.SaveChangesAsync();
        return extraction;
    }

    public async Task DeleteAsync(Guid id)
    {
        var extraction = await _context.MaterialExtractions
            .FirstOrDefaultAsync(m => m.Id == id && m.CompanyId == _tenantContext.CompanyId);

        if (extraction != null)
        {
            _context.MaterialExtractions.Remove(extraction);
            await _context.SaveChangesAsync();
        }
    }
}
