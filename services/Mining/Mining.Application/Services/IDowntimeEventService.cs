using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IDowntimeEventService
{
    Task<IEnumerable<DowntimeEventDto>> GetAllAsync();
    Task<IEnumerable<DowntimeEventDto>> GetByEquipmentIdAsync(Guid equipmentId);
    Task<DowntimeEventDto> CreateAsync(CreateDowntimeEventRequest request);
    Task<DowntimeEventDto> ResolveAsync(Guid id, ResolveDowntimeEventRequest request);
    Task DeleteAsync(Guid id);
    Task<IEnumerable<EquipmentReliabilityMetricsDto>> GetReliabilityMetricsAsync();
}
