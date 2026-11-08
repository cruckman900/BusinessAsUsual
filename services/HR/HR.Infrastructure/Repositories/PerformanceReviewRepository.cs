using HR.Domain.Entities;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace HR.Infrastructure.Repositories;

/// <summary>
/// Performance review repository implementation
/// </summary>
public class PerformanceReviewRepository : IPerformanceReviewRepository
{
    private readonly HRDbContext _context;
    private readonly ITenantContext _tenantContext;

    public PerformanceReviewRepository(HRDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<PerformanceReview>> GetAllAsync()
    {
        return await _context.PerformanceReviews
            .Where(r => r.CompanyId == _tenantContext.CompanyId)
            .Include(r => r.Employee)
            .OrderBy(r => r.DueDate)
            .ToListAsync();
    }

    public async Task<PerformanceReview?> GetByIdAsync(Guid id)
    {
        return await _context.PerformanceReviews
            .Where(r => r.CompanyId == _tenantContext.CompanyId)
            .Include(r => r.Employee)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<PerformanceReview> CreateAsync(PerformanceReview review)
    {
        review.CompanyId = _tenantContext.CompanyId;
        _context.PerformanceReviews.Add(review);
        await _context.SaveChangesAsync();
        return review;
    }

    public async Task<PerformanceReview> UpdateAsync(PerformanceReview review)
    {
        var existing = await _context.PerformanceReviews
            .Where(r => r.Id == review.Id && r.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (existing == null)
            throw new UnauthorizedAccessException($"Performance review {review.Id} not found or access denied.");

        _context.Entry(existing).CurrentValues.SetValues(review);
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(Guid id)
    {
        var review = await _context.PerformanceReviews
            .Where(r => r.Id == id && r.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (review != null)
        {
            _context.PerformanceReviews.Remove(review);
            await _context.SaveChangesAsync();
        }
    }
}
