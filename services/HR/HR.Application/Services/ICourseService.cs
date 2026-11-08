using HR.Application.DTOs;

namespace HR.Application.Services;

/// <summary>
/// Course service interface
/// </summary>
public interface ICourseService
{
    Task<IEnumerable<CourseDto>> GetAllCoursesAsync();
    Task<CourseDto?> GetCourseByIdAsync(Guid id);
    Task<CourseDto> CreateCourseAsync(CreateCourseRequest request);
    Task<CourseDto> UpdateCourseAsync(Guid id, UpdateCourseRequest request);
    Task DeleteCourseAsync(Guid id);
}
