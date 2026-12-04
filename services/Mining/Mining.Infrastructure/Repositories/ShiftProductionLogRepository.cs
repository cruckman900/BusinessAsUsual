using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class ShiftProductionLogRepository : IShiftProductionLogRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public ShiftProductionLogRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<ShiftProductionLog>> GetAllAsync()
    {
        return await _context.ShiftProductionLogs
            .Where(l => l.CompanyId == _tenantContext.CompanyId)
            .Include(l => l.ExtractionSite)
            .OrderByDescending(l => l.ShiftDate)
            .ToListAsync();
    }

    public async Task<ShiftProductionLog?> GetByIdAsync(Guid id)
    {
        return await _context.ShiftProductionLogs
            .Where(l => l.CompanyId == _tenantContext.CompanyId)
            .Include(l => l.ExtractionSite)
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<IEnumerable<ShiftProductionLog>> GetBySiteIdAsync(Guid extractionSiteId)
    {
        return await _context.ShiftProductionLogs
            .Where(l => l.CompanyId == _tenantContext.CompanyId && l.ExtractionSiteId == extractionSiteId)
            .Include(l => l.ExtractionSite)
            .OrderByDescending(l => l.ShiftDate)
            .ToListAsync();
    }

    public async Task<ShiftProductionLog> CreateAsync(ShiftProductionLog log)
    {
        log.CompanyId = _tenantContext.CompanyId;
        _context.ShiftProductionLogs.Add(log);
        await _context.SaveChangesAsync();
        return log;
    }

    public async Task<ShiftProductionLog> UpdateAsync(ShiftProductionLog log)
    {
        var exists = await _context.ShiftProductionLogs
            .AsNoTracking()
            .AnyAsync(l => l.Id == log.Id && l.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Shift production log {log.Id} not found or access denied.");

        _context.ShiftProductionLogs.Update(log);
        await _context.SaveChangesAsync();
        return log;
    }

    public async Task DeleteAsync(Guid id)
    {
        var log = await _context.ShiftProductionLogs
            .FirstOrDefaultAsync(l => l.Id == id && l.CompanyId == _tenantContext.CompanyId);

        if (log != null)
        {
            _context.ShiftProductionLogs.Remove(log);
            await _context.SaveChangesAsync();
        }
    }
}
