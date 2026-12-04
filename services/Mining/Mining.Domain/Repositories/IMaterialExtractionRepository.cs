using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IMaterialExtractionRepository
{
    Task<IEnumerable<MaterialExtraction>> GetAllAsync();
    Task<MaterialExtraction?> GetByIdAsync(Guid id);
    Task<MaterialExtraction> CreateAsync(MaterialExtraction extraction);
    Task<MaterialExtraction> UpdateAsync(MaterialExtraction extraction);
    Task DeleteAsync(Guid id);
}
