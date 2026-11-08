using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Domain.Repositories;

namespace HR.Application.Services;

/// <summary>
/// Course service implementing business logic
/// </summary>
public class CourseService : ICourseService
{
    private readonly ICourseRepository _repository;

    public CourseService(ICourseRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync()
    {
        var courses = await _repository.GetAllAsync();
        return courses.Select(MapToDto);
    }

    public async Task<CourseDto?> GetCourseByIdAsync(Guid id)
    {
        var course = await _repository.GetByIdAsync(id);
        return course == null ? null : MapToDto(course);
    }

    public async Task<CourseDto> CreateCourseAsync(CreateCourseRequest request)
    {
        if (!Enum.TryParse<CourseStatus>(request.Status, out var status))
        {
            status = CourseStatus.Active;
        }

        var course = new Course
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Category = request.Category,
            Instructor = request.Instructor,
            Duration = request.Duration,
            Format = request.Format,
            Capacity = request.Capacity,
            Status = status,
            Description = request.Description
        };

        var created = await _repository.CreateAsync(course);
        return MapToDto(created);
    }

    public async Task<CourseDto> UpdateCourseAsync(Guid id, UpdateCourseRequest request)
    {
        if (!Enum.TryParse<CourseStatus>(request.Status, out var status))
        {
            status = CourseStatus.Active;
        }

        var course = new Course
        {
            Id = id,
            Title = request.Title,
            Category = request.Category,
            Instructor = request.Instructor,
            Duration = request.Duration,
            Format = request.Format,
            EnrolledCount = request.EnrolledCount,
            Capacity = request.Capacity,
            CompletionRate = request.CompletionRate,
            Status = status,
            Description = request.Description
        };

        var updated = await _repository.UpdateAsync(course);
        return MapToDto(updated);
    }

    public async Task DeleteCourseAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    private static CourseDto MapToDto(Course course)
    {
        return new CourseDto
        {
            Id = course.Id,
            Title = course.Title,
            Category = course.Category,
            Instructor = course.Instructor,
            Duration = course.Duration,
            Format = course.Format,
            EnrolledCount = course.EnrolledCount,
            Capacity = course.Capacity,
            CompletionRate = course.CompletionRate,
            Status = course.Status.ToString(),
            Description = course.Description
        };
    }
}
