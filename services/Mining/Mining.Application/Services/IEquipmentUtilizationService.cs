using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IEquipmentUtilizationService
{
    Task<IEnumerable<EquipmentUtilizationReadingDto>> GetAllAsync();
    Task<IEnumerable<EquipmentUtilizationReadingDto>> GetByEquipmentIdAsync(Guid equipmentId);
    Task<EquipmentUtilizationReadingDto> CreateAsync(CreateEquipmentUtilizationReadingRequest request);
    Task DeleteAsync(Guid id);
}
