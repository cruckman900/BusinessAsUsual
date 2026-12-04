using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IMiningAuditLogService
{
    Task<IEnumerable<MiningAuditLogEntryDto>> GetAllAsync();
    Task<IEnumerable<MiningAuditLogEntryDto>> GetByEntityAsync(string entityType, Guid entityId);
}
