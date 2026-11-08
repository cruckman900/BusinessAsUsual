using HR.Domain.Entities;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace HR.Infrastructure.Repositories;

/// <summary>
/// Applicant repository implementation
/// </summary>
public class ApplicantRepository : IApplicantRepository
{
    private readonly HRDbContext _context;
    private readonly ITenantContext _tenantContext;

    public ApplicantRepository(HRDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<Applicant>> GetAllAsync()
    {
        return await _context.Applicants
            .Where(a => a.CompanyId == _tenantContext.CompanyId)
            .OrderByDescending(a => a.AppliedDate)
            .ToListAsync();
    }

    public async Task<Applicant?> GetByIdAsync(Guid id)
    {
        return await _context.Applicants
            .Where(a => a.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Applicant> CreateAsync(Applicant applicant)
    {
        applicant.CompanyId = _tenantContext.CompanyId;
        _context.Applicants.Add(applicant);
        await _context.SaveChangesAsync();
        return applicant;
    }

    public async Task<Applicant> UpdateAsync(Applicant applicant)
    {
        var existing = await _context.Applicants
            .Where(a => a.Id == applicant.Id && a.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (existing == null)
            throw new UnauthorizedAccessException($"Applicant {applicant.Id} not found or access denied.");

        _context.Entry(existing).CurrentValues.SetValues(applicant);
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(Guid id)
    {
        var applicant = await _context.Applicants
            .Where(a => a.Id == id && a.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (applicant != null)
        {
            _context.Applicants.Remove(applicant);
            await _context.SaveChangesAsync();
        }
    }
}
