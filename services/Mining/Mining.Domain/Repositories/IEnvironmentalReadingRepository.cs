using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IEnvironmentalReadingRepository
{
    Task<IEnumerable<EnvironmentalReading>> GetAllAsync();
    Task<EnvironmentalReading?> GetByIdAsync(Guid id);
    Task<EnvironmentalReading> CreateAsync(EnvironmentalReading reading);
    Task<EnvironmentalReading> UpdateAsync(EnvironmentalReading reading);
    Task DeleteAsync(Guid id);
}
