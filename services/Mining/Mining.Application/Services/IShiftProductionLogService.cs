using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IShiftProductionLogService
{
    Task<IEnumerable<ShiftProductionLogDto>> GetAllAsync();
    Task<ShiftProductionLogDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<ShiftProductionLogDto>> GetBySiteIdAsync(Guid extractionSiteId);
    Task<ShiftProductionLogDto> CreateAsync(CreateShiftProductionLogRequest request);
    Task<ShiftProductionLogDto> UpdateAsync(Guid id, UpdateShiftProductionLogRequest request);
    Task DeleteAsync(Guid id);
}
