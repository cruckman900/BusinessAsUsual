using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IEquipmentService
{
    Task<IEnumerable<EquipmentDto>> GetAllAsync();
    Task<EquipmentDto?> GetByIdAsync(Guid id);
    Task<EquipmentDto> CreateAsync(CreateEquipmentRequest request);
    Task<EquipmentDto> UpdateAsync(Guid id, UpdateEquipmentRequest request);
    Task DeleteAsync(Guid id);
}
