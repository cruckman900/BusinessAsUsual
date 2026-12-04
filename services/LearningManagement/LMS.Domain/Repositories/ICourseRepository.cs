using LMS.Domain.Entities;

namespace LMS.Domain.Repositories;

public interface ICourseRepository
{
    Task<Course?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Course?> GetWithModulesAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Course?> GetWithFullStructureAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>
    /// Loads the course graph with AsNoTracking for read-only display (e.g. learner preview).
    /// This guarantees the result always reflects persisted data only, even if another
    /// tracked instance of the same course (e.g. the course builder) has unsaved in-memory
    /// changes within the same scoped DbContext/Blazor circuit.
    /// </summary>
    Task<Course?> GetWithFullStructureReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Course>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Course>> GetPublishedCoursesAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Course>> GetByAuthorAsync(string authorId, CancellationToken cancellationToken = default);
    Task<Course> AddAsync(Course course, CancellationToken cancellationToken = default);
    Task UpdateAsync(Course course, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
