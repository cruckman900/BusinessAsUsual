using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IInspectionRecordService
{
    Task<IEnumerable<InspectionRecordDto>> GetAllAsync();
    Task<IEnumerable<InspectionRecordDto>> GetByEquipmentIdAsync(Guid equipmentId);
    Task<InspectionRecordDto> CreateAsync(CreateInspectionRecordRequest request);
    Task DeleteAsync(Guid id);
}
