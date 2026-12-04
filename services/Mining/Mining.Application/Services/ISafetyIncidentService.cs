using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface ISafetyIncidentService
{
    Task<IEnumerable<SafetyIncidentDto>> GetAllAsync();
    Task<SafetyIncidentDto?> GetByIdAsync(Guid id);
    Task<SafetyIncidentDto> CreateAsync(CreateSafetyIncidentRequest request);
    Task<SafetyIncidentDto> UpdateStatusAsync(Guid id, UpdateSafetyIncidentStatusRequest request);
    Task DeleteAsync(Guid id);
}
