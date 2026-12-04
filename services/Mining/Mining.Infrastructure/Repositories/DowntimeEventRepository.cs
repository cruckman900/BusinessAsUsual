using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class DowntimeEventRepository : IDowntimeEventRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public DowntimeEventRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<DowntimeEvent>> GetAllAsync()
    {
        return await _context.DowntimeEvents
            .Where(d => d.CompanyId == _tenantContext.CompanyId)
            .Include(d => d.Equipment)
            .OrderByDescending(d => d.StartedAtUtc)
            .ToListAsync();
    }

    public async Task<IEnumerable<DowntimeEvent>> GetByEquipmentIdAsync(Guid equipmentId)
    {
        return await _context.DowntimeEvents
            .Where(d => d.CompanyId == _tenantContext.CompanyId && d.EquipmentId == equipmentId)
            .Include(d => d.Equipment)
            .OrderByDescending(d => d.StartedAtUtc)
            .ToListAsync();
    }

    public async Task<DowntimeEvent?> GetByIdAsync(Guid id)
    {
        return await _context.DowntimeEvents
            .Where(d => d.CompanyId == _tenantContext.CompanyId)
            .Include(d => d.Equipment)
            .FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<DowntimeEvent> CreateAsync(DowntimeEvent downtimeEvent)
    {
        downtimeEvent.CompanyId = _tenantContext.CompanyId;
        _context.DowntimeEvents.Add(downtimeEvent);
        await _context.SaveChangesAsync();
        return downtimeEvent;
    }

    public async Task<DowntimeEvent> UpdateAsync(DowntimeEvent downtimeEvent)
    {
        var exists = await _context.DowntimeEvents
            .AsNoTracking()
            .AnyAsync(d => d.Id == downtimeEvent.Id && d.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Downtime event {downtimeEvent.Id} not found or access denied.");

        _context.DowntimeEvents.Update(downtimeEvent);
        await _context.SaveChangesAsync();
        return downtimeEvent;
    }

    public async Task DeleteAsync(Guid id)
    {
        var downtimeEvent = await _context.DowntimeEvents
            .FirstOrDefaultAsync(d => d.Id == id && d.CompanyId == _tenantContext.CompanyId);

        if (downtimeEvent != null)
        {
            _context.DowntimeEvents.Remove(downtimeEvent);
            await _context.SaveChangesAsync();
        }
    }
}
