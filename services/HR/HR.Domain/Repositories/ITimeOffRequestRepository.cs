using HR.Domain.Entities;

namespace HR.Domain.Repositories;

/// <summary>
/// Repository interface for TimeOffRequest operations
/// </summary>
public interface ITimeOffRequestRepository
{
    Task<IEnumerable<TimeOffRequest>> GetAllAsync();
    Task<TimeOffRequest?> GetByIdAsync(Guid id);
    Task<IEnumerable<TimeOffRequest>> GetByEmployeeIdAsync(Guid employeeId);
    Task<TimeOffRequest> CreateAsync(TimeOffRequest request);
    Task<TimeOffRequest> UpdateAsync(TimeOffRequest request);
    Task DeleteAsync(Guid id);
}
