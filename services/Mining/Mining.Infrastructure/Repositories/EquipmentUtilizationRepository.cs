using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class EquipmentUtilizationRepository : IEquipmentUtilizationRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public EquipmentUtilizationRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<EquipmentUtilizationReading>> GetAllAsync()
    {
        return await _context.EquipmentUtilizationReadings
            .Where(u => u.CompanyId == _tenantContext.CompanyId)
            .Include(u => u.Equipment)
            .OrderByDescending(u => u.RecordedAtUtc)
            .ToListAsync();
    }

    public async Task<IEnumerable<EquipmentUtilizationReading>> GetByEquipmentIdAsync(Guid equipmentId)
    {
        return await _context.EquipmentUtilizationReadings
            .Where(u => u.CompanyId == _tenantContext.CompanyId && u.EquipmentId == equipmentId)
            .Include(u => u.Equipment)
            .OrderByDescending(u => u.RecordedAtUtc)
            .ToListAsync();
    }

    public async Task<EquipmentUtilizationReading> CreateAsync(EquipmentUtilizationReading reading)
    {
        reading.CompanyId = _tenantContext.CompanyId;
        _context.EquipmentUtilizationReadings.Add(reading);
        await _context.SaveChangesAsync();
        return reading;
    }

    public async Task DeleteAsync(Guid id)
    {
        var reading = await _context.EquipmentUtilizationReadings
            .FirstOrDefaultAsync(u => u.Id == id && u.CompanyId == _tenantContext.CompanyId);

        if (reading != null)
        {
            _context.EquipmentUtilizationReadings.Remove(reading);
            await _context.SaveChangesAsync();
        }
    }
}
