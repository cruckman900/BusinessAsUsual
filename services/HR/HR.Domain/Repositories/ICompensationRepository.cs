using HR.Domain.Entities;

namespace HR.Domain.Repositories;

/// <summary>
/// Repository interface for CompensationRecord operations
/// </summary>
public interface ICompensationRepository
{
    Task<IEnumerable<CompensationRecord>> GetAllAsync();
    Task<CompensationRecord?> GetByIdAsync(Guid id);
    Task<IEnumerable<CompensationRecord>> GetByEmployeeIdAsync(Guid employeeId);
    Task<CompensationRecord> CreateAsync(CompensationRecord record);
    Task<CompensationRecord> UpdateAsync(CompensationRecord record);
    Task DeleteAsync(Guid id);
}
