using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IInspectionRecordRepository
{
    Task<IEnumerable<InspectionRecord>> GetAllAsync();
    Task<IEnumerable<InspectionRecord>> GetByEquipmentIdAsync(Guid equipmentId);
    Task<InspectionRecord?> GetByIdAsync(Guid id);
    Task<InspectionRecord> CreateAsync(InspectionRecord record);
    Task DeleteAsync(Guid id);
}
