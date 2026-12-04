using LMS.Application.Common;
using LMS.Domain.DTOs;
using LMS.Domain.Repositories;

namespace LMS.Application.Features.LearningPaths.Queries;

public class GetLearningPathByIdQuery : IQuery<Result<LearningPathDto>>
{
    public Guid PathId { get; set; }
}

public class GetLearningPathByIdQueryHandler : IQueryHandler<GetLearningPathByIdQuery, Result<LearningPathDto>>
{
    private readonly ILearningPathRepository _pathRepository;

    public GetLearningPathByIdQueryHandler(ILearningPathRepository pathRepository)
    {
        _pathRepository = pathRepository;
    }

    public async Task<Result<LearningPathDto>> HandleAsync(GetLearningPathByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var path = await _pathRepository.GetWithCoursesAsync(query.PathId, cancellationToken);
            if (path == null)
            {
                return Result<LearningPathDto>.Fail("Learning path not found");
            }

            var dto = new LearningPathDto
            {
                Id = path.Id,
                Title = path.Title,
                Description = path.Description,
                Category = path.Category,
                Difficulty = path.Difficulty.ToString(),
                EstimatedHours = path.EstimatedHours,
                IsPublished = path.IsPublished,
                CourseCount = path.Courses.Count,
                Courses = path.Courses.OrderBy(c => c.OrderIndex).Select(c => new LearningPathCourseDto
                {
                    CourseId = c.CourseId,
                    CourseTitle = c.Course?.Title ?? "Unknown",
                    OrderIndex = c.OrderIndex,
                    IsRequired = c.IsRequired,
                    IsCompleted = false,
                    IsLocked = false
                }).ToList()
            };

            return Result<LearningPathDto>.Ok(dto);
        }
        catch (Exception ex)
        {
            return Result<LearningPathDto>.Fail($"Failed to retrieve learning path: {ex.Message}");
        }
    }
}
