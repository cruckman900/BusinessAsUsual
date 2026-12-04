using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IProductionTargetService
{
    Task<IEnumerable<ProductionTargetDto>> GetAllAsync();
    Task<ProductionTargetDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<ProductionTargetDto>> GetBySiteIdAsync(Guid extractionSiteId);
    Task<ProductionTargetDto> CreateAsync(CreateProductionTargetRequest request);
    Task<ProductionTargetDto> UpdateAsync(Guid id, UpdateProductionTargetRequest request);
    Task DeleteAsync(Guid id);
}
