using Mining.Domain.Entities;

namespace Mining.Domain.Repositories;

public interface IMiningAuditLogRepository
{
    Task<IEnumerable<MiningAuditLogEntry>> GetAllAsync();
    Task<IEnumerable<MiningAuditLogEntry>> GetByEntityAsync(string entityType, Guid entityId);
    Task<MiningAuditLogEntry> CreateAsync(MiningAuditLogEntry entry);
}
