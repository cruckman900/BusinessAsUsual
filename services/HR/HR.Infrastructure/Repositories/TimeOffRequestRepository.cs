using HR.Domain.Entities;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace HR.Infrastructure.Repositories;

/// <summary>
/// TimeOffRequest repository implementation
/// </summary>
public class TimeOffRequestRepository : ITimeOffRequestRepository
{
    private readonly HRDbContext _context;
    private readonly ITenantContext _tenantContext;

    public TimeOffRequestRepository(HRDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<TimeOffRequest>> GetAllAsync()
    {
        return await _context.TimeOffRequests
            .Include(t => t.Employee)
            .Where(t => t.CompanyId == _tenantContext.CompanyId)
            .OrderByDescending(t => t.StartDate)
            .ToListAsync();
    }

    public async Task<TimeOffRequest?> GetByIdAsync(Guid id)
    {
        return await _context.TimeOffRequests
            .Include(t => t.Employee)
            .Where(t => t.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<IEnumerable<TimeOffRequest>> GetByEmployeeIdAsync(Guid employeeId)
    {
        return await _context.TimeOffRequests
            .Include(t => t.Employee)
            .Where(t => t.CompanyId == _tenantContext.CompanyId && t.EmployeeId == employeeId)
            .OrderByDescending(t => t.StartDate)
            .ToListAsync();
    }

    public async Task<TimeOffRequest> CreateAsync(TimeOffRequest request)
    {
        request.CompanyId = _tenantContext.CompanyId;
        _context.TimeOffRequests.Add(request);
        await _context.SaveChangesAsync();
        return request;
    }

    public async Task<TimeOffRequest> UpdateAsync(TimeOffRequest request)
    {
        var existing = await _context.TimeOffRequests
            .Where(t => t.Id == request.Id && t.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (existing == null)
            throw new UnauthorizedAccessException($"TimeOffRequest {request.Id} not found or access denied.");

        _context.Entry(existing).CurrentValues.SetValues(request);
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(Guid id)
    {
        var request = await _context.TimeOffRequests
            .Where(t => t.Id == id && t.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (request != null)
        {
            _context.TimeOffRequests.Remove(request);
            await _context.SaveChangesAsync();
        }
    }
}
