using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class EnvironmentalReadingRepository : IEnvironmentalReadingRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public EnvironmentalReadingRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<EnvironmentalReading>> GetAllAsync()
    {
        return await _context.EnvironmentalReadings
            .Where(r => r.CompanyId == _tenantContext.CompanyId)
            .Include(r => r.ExtractionSite)
            .OrderByDescending(r => r.RecordedAtUtc)
            .ToListAsync();
    }

    public async Task<EnvironmentalReading?> GetByIdAsync(Guid id)
    {
        return await _context.EnvironmentalReadings
            .Where(r => r.CompanyId == _tenantContext.CompanyId)
            .Include(r => r.ExtractionSite)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<EnvironmentalReading> CreateAsync(EnvironmentalReading reading)
    {
        reading.CompanyId = _tenantContext.CompanyId;
        _context.EnvironmentalReadings.Add(reading);
        await _context.SaveChangesAsync();
        return reading;
    }

    public async Task<EnvironmentalReading> UpdateAsync(EnvironmentalReading reading)
    {
        var exists = await _context.EnvironmentalReadings
            .AsNoTracking()
            .AnyAsync(r => r.Id == reading.Id && r.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Environmental reading {reading.Id} not found or access denied.");

        _context.EnvironmentalReadings.Update(reading);
        await _context.SaveChangesAsync();
        return reading;
    }

    public async Task DeleteAsync(Guid id)
    {
        var reading = await _context.EnvironmentalReadings
            .FirstOrDefaultAsync(r => r.Id == id && r.CompanyId == _tenantContext.CompanyId);

        if (reading != null)
        {
            _context.EnvironmentalReadings.Remove(reading);
            await _context.SaveChangesAsync();
        }
    }
}
