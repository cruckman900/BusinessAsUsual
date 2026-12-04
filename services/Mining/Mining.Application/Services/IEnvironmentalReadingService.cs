using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IEnvironmentalReadingService
{
    Task<IEnumerable<EnvironmentalReadingDto>> GetAllAsync();
    Task<EnvironmentalReadingDto?> GetByIdAsync(Guid id);
    Task<EnvironmentalReadingDto> CreateAsync(CreateEnvironmentalReadingRequest request);
    Task<EnvironmentalReadingDto> UpdateAsync(Guid id, UpdateEnvironmentalReadingRequest request);
    Task DeleteAsync(Guid id);
}
