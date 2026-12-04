using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IProductionTargetRepository
{
    Task<IEnumerable<ProductionTarget>> GetAllAsync();
    Task<ProductionTarget?> GetByIdAsync(Guid id);
    Task<IEnumerable<ProductionTarget>> GetBySiteIdAsync(Guid extractionSiteId);
    Task<ProductionTarget> CreateAsync(ProductionTarget target);
    Task<ProductionTarget> UpdateAsync(ProductionTarget target);
    Task DeleteAsync(Guid id);
}
