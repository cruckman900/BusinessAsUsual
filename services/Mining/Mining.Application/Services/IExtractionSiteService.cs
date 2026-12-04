using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IExtractionSiteService
{
    Task<IEnumerable<ExtractionSiteDto>> GetAllAsync();
    Task<ExtractionSiteDto?> GetByIdAsync(Guid id);
    Task<ExtractionSiteDto> CreateAsync(CreateExtractionSiteRequest request);
    Task<ExtractionSiteDto> UpdateAsync(Guid id, UpdateExtractionSiteRequest request);
    Task DeleteAsync(Guid id);
}
