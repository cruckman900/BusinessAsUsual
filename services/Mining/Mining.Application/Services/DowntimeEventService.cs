using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Tracks equipment downtime events and derives MTBF (mean time between
/// failures) and MTTR (mean time to repair) metrics per piece of equipment.
/// Also flips Equipment.Status to UnderMaintenance while downtime is open.
/// </summary>
public class DowntimeEventService : IDowntimeEventService
{
    private readonly IDowntimeEventRepository _repository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IMiningAuditLogRepository _auditLogRepository;

    public DowntimeEventService(
        IDowntimeEventRepository repository,
        IEquipmentRepository equipmentRepository,
        IMiningAuditLogRepository auditLogRepository)
    {
        _repository = repository;
        _equipmentRepository = equipmentRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IEnumerable<DowntimeEventDto>> GetAllAsync()
    {
        var events = await _repository.GetAllAsync();
        return events.Select(MapToDto);
    }

    public async Task<IEnumerable<DowntimeEventDto>> GetByEquipmentIdAsync(Guid equipmentId)
    {
        var events = await _repository.GetByEquipmentIdAsync(equipmentId);
        return events.Select(MapToDto);
    }

    public async Task<DowntimeEventDto> CreateAsync(CreateDowntimeEventRequest request)
    {
        var downtimeEvent = new DowntimeEvent
        {
            EquipmentId = request.EquipmentId,
            Reason = request.Reason,
            StartedAtUtc = request.StartedAtUtc ?? DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(downtimeEvent);

        var equipment = await _equipmentRepository.GetByIdAsync(request.EquipmentId);
        if (equipment != null && equipment.Status == EquipmentStatus.Operational)
        {
            equipment.Status = EquipmentStatus.UnderMaintenance;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _equipmentRepository.UpdateAsync(equipment);
        }

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = created.CompanyId,
            EntityType = nameof(DowntimeEvent),
            EntityId = created.Id,
            Action = "Created",
            NewValue = $"Reason={created.Reason}, Equipment={created.EquipmentId}"
        });

        return MapToDto(created);
    }

    public async Task<DowntimeEventDto> ResolveAsync(Guid id, ResolveDowntimeEventRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Downtime event {id} not found");

        existing.EndedAtUtc = request.EndedAtUtc ?? DateTime.UtcNow;
        var updated = await _repository.UpdateAsync(existing);

        var equipment = await _equipmentRepository.GetByIdAsync(updated.EquipmentId);
        if (equipment != null && equipment.Status == EquipmentStatus.UnderMaintenance)
        {
            equipment.Status = EquipmentStatus.Operational;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _equipmentRepository.UpdateAsync(equipment);
        }

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = updated.CompanyId,
            EntityType = nameof(DowntimeEvent),
            EntityId = updated.Id,
            Action = "Resolved",
            NewValue = updated.EndedAtUtc?.ToString("O")
        });

        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    public async Task<IEnumerable<EquipmentReliabilityMetricsDto>> GetReliabilityMetricsAsync()
    {
        var allEvents = (await _repository.GetAllAsync()).ToList();

        return allEvents
            .GroupBy(e => e.EquipmentId)
            .Select(group =>
            {
                var ordered = group.OrderBy(e => e.StartedAtUtc).ToList();
                var resolved = ordered.Where(e => e.EndedAtUtc.HasValue).ToList();

                double? mttr = resolved.Count > 0
                    ? resolved.Average(e => (e.EndedAtUtc!.Value - e.StartedAtUtc).TotalHours)
                    : null;

                double? mtbf = null;
                if (ordered.Count > 1)
                {
                    var gaps = new List<double>();
                    for (var i = 1; i < ordered.Count; i++)
                    {
                        gaps.Add((ordered[i].StartedAtUtc - ordered[i - 1].StartedAtUtc).TotalHours);
                    }
                    mtbf = gaps.Count > 0 ? gaps.Average() : null;
                }

                return new EquipmentReliabilityMetricsDto
                {
                    EquipmentId = group.Key,
                    EquipmentName = group.First().Equipment?.Name,
                    FailureCount = group.Count(),
                    MeanTimeBetweenFailuresHours = mtbf,
                    MeanTimeToRepairHours = mttr
                };
            })
            .ToList();
    }

    private static DowntimeEventDto MapToDto(DowntimeEvent downtimeEvent)
    {
        return new DowntimeEventDto
        {
            Id = downtimeEvent.Id,
            EquipmentId = downtimeEvent.EquipmentId,
            EquipmentName = downtimeEvent.Equipment?.Name,
            Reason = downtimeEvent.Reason,
            StartedAtUtc = downtimeEvent.StartedAtUtc,
            EndedAtUtc = downtimeEvent.EndedAtUtc,
            DurationHours = downtimeEvent.EndedAtUtc.HasValue
                ? (downtimeEvent.EndedAtUtc.Value - downtimeEvent.StartedAtUtc).TotalHours
                : null
        };
    }
}
