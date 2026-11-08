using HR.Application.DTOs;

namespace HR.Application.Services;

/// <summary>
/// Performance review service interface
/// </summary>
public interface IPerformanceReviewService
{
    Task<IEnumerable<PerformanceReviewDto>> GetAllReviewsAsync();
    Task<PerformanceReviewDto?> GetReviewByIdAsync(Guid id);
    Task<PerformanceReviewDto> CreateReviewAsync(CreatePerformanceReviewRequest request);
    Task<PerformanceReviewDto> UpdateReviewAsync(Guid id, UpdatePerformanceReviewRequest request);
    Task DeleteReviewAsync(Guid id);
}
