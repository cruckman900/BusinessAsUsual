using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IDowntimeEventRepository
{
    Task<IEnumerable<DowntimeEvent>> GetAllAsync();
    Task<IEnumerable<DowntimeEvent>> GetByEquipmentIdAsync(Guid equipmentId);
    Task<DowntimeEvent?> GetByIdAsync(Guid id);
    Task<DowntimeEvent> CreateAsync(DowntimeEvent downtimeEvent);
    Task<DowntimeEvent> UpdateAsync(DowntimeEvent downtimeEvent);
    Task DeleteAsync(Guid id);
}
