using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IMaterialExtractionService
{
    Task<IEnumerable<MaterialExtractionDto>> GetAllAsync();
    Task<MaterialExtractionDto?> GetByIdAsync(Guid id);
    Task<MaterialExtractionDto> CreateAsync(CreateMaterialExtractionRequest request);
    Task<MaterialExtractionDto> UpdateStatusAsync(Guid id, UpdateMaterialExtractionStatusRequest request);
    Task DeleteAsync(Guid id);
}
