using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class EquipmentRepository : IEquipmentRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public EquipmentRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<Equipment>> GetAllAsync()
    {
        return await _context.Equipment
            .Where(e => e.CompanyId == _tenantContext.CompanyId)
            .Include(e => e.ExtractionSite)
            .OrderBy(e => e.Name)
            .ToListAsync();
    }

    public async Task<Equipment?> GetByIdAsync(Guid id)
    {
        return await _context.Equipment
            .Where(e => e.CompanyId == _tenantContext.CompanyId)
            .Include(e => e.ExtractionSite)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<Equipment> CreateAsync(Equipment equipment)
    {
        equipment.CompanyId = _tenantContext.CompanyId;
        _context.Equipment.Add(equipment);
        await _context.SaveChangesAsync();
        return equipment;
    }

    public async Task<Equipment> UpdateAsync(Equipment equipment)
    {
        var exists = await _context.Equipment
            .AsNoTracking()
            .AnyAsync(e => e.Id == equipment.Id && e.CompanyId == _tenantContext.CompanyId);

        if (!exists)
            throw new UnauthorizedAccessException($"Equipment {equipment.Id} not found or access denied.");

        _context.Equipment.Update(equipment);
        await _context.SaveChangesAsync();
        return equipment;
    }

    public async Task DeleteAsync(Guid id)
    {
        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == _tenantContext.CompanyId);

        if (equipment != null)
        {
            _context.Equipment.Remove(equipment);
            await _context.SaveChangesAsync();
        }
    }
}
