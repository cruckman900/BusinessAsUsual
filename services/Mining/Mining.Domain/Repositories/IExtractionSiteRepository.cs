using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IExtractionSiteRepository
{
    Task<IEnumerable<ExtractionSite>> GetAllAsync();
    Task<ExtractionSite?> GetByIdAsync(Guid id);
    Task<ExtractionSite> CreateAsync(ExtractionSite site);
    Task<ExtractionSite> UpdateAsync(ExtractionSite site);
    Task DeleteAsync(Guid id);
}
