using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface ISafetyIncidentRepository
{
    Task<IEnumerable<SafetyIncident>> GetAllAsync();
    Task<SafetyIncident?> GetByIdAsync(Guid id);
    Task<SafetyIncident> CreateAsync(SafetyIncident incident);
    Task<SafetyIncident> UpdateAsync(SafetyIncident incident);
    Task DeleteAsync(Guid id);
}
