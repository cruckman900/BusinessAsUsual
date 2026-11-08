using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Domain.Repositories;

namespace HR.Application.Services;

/// <summary>
/// Performance review service implementing business logic
/// </summary>
public class PerformanceReviewService : IPerformanceReviewService
{
    private readonly IPerformanceReviewRepository _repository;

    public PerformanceReviewService(IPerformanceReviewRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<PerformanceReviewDto>> GetAllReviewsAsync()
    {
        var reviews = await _repository.GetAllAsync();
        return reviews.Select(MapToDto);
    }

    public async Task<PerformanceReviewDto?> GetReviewByIdAsync(Guid id)
    {
        var review = await _repository.GetByIdAsync(id);
        return review == null ? null : MapToDto(review);
    }

    public async Task<PerformanceReviewDto> CreateReviewAsync(CreatePerformanceReviewRequest request)
    {
        if (!Enum.TryParse<PerformanceReviewStatus>(request.Status, out var status))
        {
            status = PerformanceReviewStatus.NotStarted;
        }

        var review = new PerformanceReview
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            ReviewerName = request.ReviewerName,
            ReviewCycle = request.ReviewCycle,
            DueDate = request.DueDate,
            Status = status,
            Notes = request.Notes
        };

        var created = await _repository.CreateAsync(review);
        return MapToDto(created);
    }

    public async Task<PerformanceReviewDto> UpdateReviewAsync(Guid id, UpdatePerformanceReviewRequest request)
    {
        if (!Enum.TryParse<PerformanceReviewStatus>(request.Status, out var status))
        {
            status = PerformanceReviewStatus.NotStarted;
        }

        var review = new PerformanceReview
        {
            Id = id,
            ReviewerName = request.ReviewerName,
            ReviewCycle = request.ReviewCycle,
            DueDate = request.DueDate,
            CompletedDate = request.CompletedDate,
            Status = status,
            OverallRating = request.OverallRating,
            Notes = request.Notes
        };

        var updated = await _repository.UpdateAsync(review);
        return MapToDto(updated);
    }

    public async Task DeleteReviewAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    private static PerformanceReviewDto MapToDto(PerformanceReview review)
    {
        return new PerformanceReviewDto
        {
            Id = review.Id,
            EmployeeId = review.EmployeeId,
            EmployeeName = review.Employee != null ? $"{review.Employee.FirstName} {review.Employee.LastName}" : string.Empty,
            ReviewerName = review.ReviewerName,
            ReviewCycle = review.ReviewCycle,
            DueDate = review.DueDate,
            CompletedDate = review.CompletedDate,
            Status = review.Status.ToString(),
            OverallRating = review.OverallRating,
            Notes = review.Notes
        };
    }
}
