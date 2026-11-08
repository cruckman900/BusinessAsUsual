using HR.Domain.Entities;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace HR.Infrastructure.Repositories;

/// <summary>
/// CompensationRecord repository implementation
/// </summary>
public class CompensationRepository : ICompensationRepository
{
    private readonly HRDbContext _context;
    private readonly ITenantContext _tenantContext;

    public CompensationRepository(HRDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<CompensationRecord>> GetAllAsync()
    {
        return await _context.CompensationRecords
            .Include(c => c.Employee)
            .Where(c => c.CompanyId == _tenantContext.CompanyId)
            .OrderByDescending(c => c.EffectiveDate)
            .ToListAsync();
    }

    public async Task<CompensationRecord?> GetByIdAsync(Guid id)
    {
        return await _context.CompensationRecords
            .Include(c => c.Employee)
            .Where(c => c.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<IEnumerable<CompensationRecord>> GetByEmployeeIdAsync(Guid employeeId)
    {
        return await _context.CompensationRecords
            .Include(c => c.Employee)
            .Where(c => c.CompanyId == _tenantContext.CompanyId && c.EmployeeId == employeeId)
            .OrderByDescending(c => c.EffectiveDate)
            .ToListAsync();
    }

    public async Task<CompensationRecord> CreateAsync(CompensationRecord record)
    {
        record.CompanyId = _tenantContext.CompanyId;
        _context.CompensationRecords.Add(record);
        await _context.SaveChangesAsync();
        return record;
    }

    public async Task<CompensationRecord> UpdateAsync(CompensationRecord record)
    {
        var existing = await _context.CompensationRecords
            .Where(c => c.Id == record.Id && c.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (existing == null)
            throw new UnauthorizedAccessException($"CompensationRecord {record.Id} not found or access denied.");

        _context.Entry(existing).CurrentValues.SetValues(record);
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(Guid id)
    {
        var record = await _context.CompensationRecords
            .Where(c => c.Id == id && c.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (record != null)
        {
            _context.CompensationRecords.Remove(record);
            await _context.SaveChangesAsync();
        }
    }
}
