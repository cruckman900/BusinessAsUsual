using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IPermitRepository
{
    Task<IEnumerable<Permit>> GetAllAsync();
    Task<Permit?> GetByIdAsync(Guid id);
    Task<Permit> CreateAsync(Permit permit);
    Task<Permit> UpdateAsync(Permit permit);
    Task DeleteAsync(Guid id);
}
