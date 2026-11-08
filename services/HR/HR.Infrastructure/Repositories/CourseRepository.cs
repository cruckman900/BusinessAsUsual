using HR.Domain.Entities;
using HR.Domain.Repositories;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using BusinessAsUsual.Application.Services;

namespace HR.Infrastructure.Repositories;

/// <summary>
/// Course repository implementation
/// </summary>
public class CourseRepository : ICourseRepository
{
    private readonly HRDbContext _context;
    private readonly ITenantContext _tenantContext;

    public CourseRepository(HRDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<IEnumerable<Course>> GetAllAsync()
    {
        return await _context.Courses
            .Where(c => c.CompanyId == _tenantContext.CompanyId)
            .OrderBy(c => c.Title)
            .ToListAsync();
    }

    public async Task<Course?> GetByIdAsync(Guid id)
    {
        return await _context.Courses
            .Where(c => c.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Course> CreateAsync(Course course)
    {
        course.CompanyId = _tenantContext.CompanyId;
        _context.Courses.Add(course);
        await _context.SaveChangesAsync();
        return course;
    }

    public async Task<Course> UpdateAsync(Course course)
    {
        var existing = await _context.Courses
            .Where(c => c.Id == course.Id && c.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (existing == null)
            throw new UnauthorizedAccessException($"Course {course.Id} not found or access denied.");

        _context.Entry(existing).CurrentValues.SetValues(course);
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(Guid id)
    {
        var course = await _context.Courses
            .Where(c => c.Id == id && c.CompanyId == _tenantContext.CompanyId)
            .FirstOrDefaultAsync();

        if (course != null)
        {
            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();
        }
    }
}
