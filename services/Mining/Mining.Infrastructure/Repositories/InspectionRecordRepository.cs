using Mining.Domain.Entities;
using Mining.Domain.Repositories;
using Mining.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace Mining.Infrastructure.Repositories;

public class InspectionRecordRepository : IInspectionRecordRepository
{
    private readonly MiningDbContext _context;
    private readonly ITenantContext _tenantContext;

    public InspectionRecordRepository(MiningDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<InspectionRecord>> GetAllAsync()
    {
        return await _context.InspectionRecords
            .Where(r => r.CompanyId == _tenantContext.CompanyId)
            .Include(r => r.Equipment)
            .OrderByDescending(r => r.InspectionDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<InspectionRecord>> GetByEquipmentIdAsync(Guid equipmentId)
    {
        return await _context.InspectionRecords
            .Where(r => r.CompanyId == _tenantContext.CompanyId && r.EquipmentId == equipmentId)
            .Include(r => r.Equipment)
            .OrderByDescending(r => r.InspectionDate)
            .ToListAsync();
    }

    public async Task<InspectionRecord?> GetByIdAsync(Guid id)
    {
        return await _context.InspectionRecords
            .Where(r => r.CompanyId == _tenantContext.CompanyId)
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<InspectionRecord> CreateAsync(InspectionRecord record)
    {
        record.CompanyId = _tenantContext.CompanyId;
        _context.InspectionRecords.Add(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task DeleteAsync(Guid id)
    {
        var record = await _context.InspectionRecords
            .FirstOrDefaultAsync(r => r.Id == id && r.CompanyId == _tenantContext.CompanyId);

        if (record != null)
        {
            _context.InspectionRecords.Remove(record);
            await _context.SaveChangesAsync();
        }
    }
}
