using HR.Domain.Entities;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace HR.Infrastructure.Repositories;

/// <summary>
/// EmployeeDemographics repository implementation
/// </summary>
public class EmployeeDemographicsRepository : IEmployeeDemographicsRepository
{
    private readonly HRDbContext _context;
    private readonly ITenantContext _tenantContext;

    public EmployeeDemographicsRepository(HRDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<EmployeeDemographics>> GetAllAsync()
    {
        return await _context.EmployeeDemographics
            .Where(d => d.CompanyId == _tenantContext.CompanyId)
            .ToListAsync();
    }

    public async Task<EmployeeDemographics?> GetByEmployeeIdAsync(Guid employeeId)
    {
        return await _context.EmployeeDemographics
            .Where(d => d.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync(d => d.EmployeeId == employeeId);
    }

    public async Task<EmployeeDemographics> CreateAsync(EmployeeDemographics demographics)
    {
        demographics.CompanyId = _tenantContext.CompanyId;
        _context.EmployeeDemographics.Add(demographics);
        await _context.SaveChangesAsync();
        return demographics;
    }

    public async Task<EmployeeDemographics> UpdateAsync(EmployeeDemographics demographics)
    {
        var existing = await _context.EmployeeDemographics
            .Where(d => d.Id == demographics.Id && d.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (existing == null)
            throw new UnauthorizedAccessException($"EmployeeDemographics {demographics.Id} not found or access denied.");

        _context.Entry(existing).CurrentValues.SetValues(demographics);
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(Guid id)
    {
        var demographics = await _context.EmployeeDemographics
            .Where(d => d.Id == id && d.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (demographics != null)
        {
            _context.EmployeeDemographics.Remove(demographics);
            await _context.SaveChangesAsync();
        }
    }
}
