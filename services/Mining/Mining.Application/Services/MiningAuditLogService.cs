using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class MiningAuditLogService : IMiningAuditLogService
{
    private readonly IMiningAuditLogRepository _repository;

    public MiningAuditLogService(IMiningAuditLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<MiningAuditLogEntryDto>> GetAllAsync()
    {
        var entries = await _repository.GetAllAsync();
        return entries.Select(MapToDto);
    }

    public async Task<IEnumerable<MiningAuditLogEntryDto>> GetByEntityAsync(string entityType, Guid entityId)
    {
        var entries = await _repository.GetByEntityAsync(entityType, entityId);
        return entries.Select(MapToDto);
    }

    private static MiningAuditLogEntryDto MapToDto(MiningAuditLogEntry entry)
    {
        return new MiningAuditLogEntryDto
        {
            Id = entry.Id,
            EntityType = entry.EntityType,
            EntityId = entry.EntityId,
            Action = entry.Action,
            OldValue = entry.OldValue,
            NewValue = entry.NewValue,
            PerformedBy = entry.PerformedBy,
            PerformedAtUtc = entry.PerformedAtUtc
        };
    }
}
