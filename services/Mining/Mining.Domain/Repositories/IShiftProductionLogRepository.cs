using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IShiftProductionLogRepository
{
    Task<IEnumerable<ShiftProductionLog>> GetAllAsync();
    Task<ShiftProductionLog?> GetByIdAsync(Guid id);
    Task<IEnumerable<ShiftProductionLog>> GetBySiteIdAsync(Guid extractionSiteId);
    Task<ShiftProductionLog> CreateAsync(ShiftProductionLog log);
    Task<ShiftProductionLog> UpdateAsync(ShiftProductionLog log);
    Task DeleteAsync(Guid id);
}
