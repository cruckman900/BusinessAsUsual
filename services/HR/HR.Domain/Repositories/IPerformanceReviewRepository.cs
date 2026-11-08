using HR.Domain.Entities;

namespace HR.Domain.Repositories;

/// <summary>
/// Repository interface for PerformanceReview operations
/// </summary>
public interface IPerformanceReviewRepository
{
    Task<IEnumerable<PerformanceReview>> GetAllAsync();
    Task<PerformanceReview?> GetByIdAsync(Guid id);
    Task<PerformanceReview> CreateAsync(PerformanceReview review);
    Task<PerformanceReview> UpdateAsync(PerformanceReview review);
    Task DeleteAsync(Guid id);
}
