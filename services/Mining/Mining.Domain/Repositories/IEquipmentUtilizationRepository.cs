using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IEquipmentUtilizationRepository
{
    Task<IEnumerable<EquipmentUtilizationReading>> GetAllAsync();
    Task<IEnumerable<EquipmentUtilizationReading>> GetByEquipmentIdAsync(Guid equipmentId);
    Task<EquipmentUtilizationReading> CreateAsync(EquipmentUtilizationReading reading);
    Task DeleteAsync(Guid id);
}
