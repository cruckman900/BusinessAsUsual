using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Manages safety/equipment-failure incident reports. High and Critical
/// severity incidents publish <see cref="SafetyIncidentReportedIntegrationEvent"/>
/// immediately on creation so Logistics can recall affected equipment
/// shipments or dispatch priority replacement parts/rescue equipment.
/// </summary>
public class SafetyIncidentService : ISafetyIncidentService
{
    private readonly ISafetyIncidentRepository _repository;
    private readonly IExtractionSiteRepository _siteRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IMiningAuditLogRepository _auditLogRepository;
    private readonly IEventBus _eventBus;

    public SafetyIncidentService(
        ISafetyIncidentRepository repository,
        IExtractionSiteRepository siteRepository,
        IEquipmentRepository equipmentRepository,
        IMiningAuditLogRepository auditLogRepository,
        IEventBus eventBus)
    {
        _repository = repository;
        _siteRepository = siteRepository;
        _equipmentRepository = equipmentRepository;
        _auditLogRepository = auditLogRepository;
        _eventBus = eventBus;
    }

    public async Task<IEnumerable<SafetyIncidentDto>> GetAllAsync()
    {
        var incidents = await _repository.GetAllAsync();
        return incidents.Select(MapToDto);
    }

    public async Task<SafetyIncidentDto?> GetByIdAsync(Guid id)
    {
        var incident = await _repository.GetByIdAsync(id);
        return incident == null ? null : MapToDto(incident);
    }

    public async Task<SafetyIncidentDto> CreateAsync(CreateSafetyIncidentRequest request)
    {
        Enum.TryParse<IncidentSeverity>(request.Severity, out var severity);
        Enum.TryParse<RegulatoryClassification>(request.RegulatoryClassification, out var regulatoryClassification);

        var incident = new SafetyIncident
        {
            ExtractionSiteId = request.ExtractionSiteId,
            EquipmentId = request.EquipmentId,
            Title = request.Title,
            Description = request.Description,
            Severity = severity == default ? IncidentSeverity.Low : severity,
            Status = IncidentStatus.Reported,
            ReportedAtUtc = DateTime.UtcNow,
            RegulatoryClassification = regulatoryClassification,
            IsLostTimeInjury = request.IsLostTimeInjury,
            LostTimeDays = request.LostTimeDays,
            RegulatoryReportNumber = request.RegulatoryReportNumber
        };

        var created = await _repository.CreateAsync(incident);

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = created.CompanyId,
            EntityType = nameof(SafetyIncident),
            EntityId = created.Id,
            Action = "Created",
            NewValue = $"Severity={created.Severity}, RegulatoryClassification={created.RegulatoryClassification}"
        });

        // High/Critical severity incidents immediately notify Logistics so equipment
        // recalls or priority shipments can be initiated without waiting on manual follow-up.
        if (created.Severity is IncidentSeverity.High or IncidentSeverity.Critical)
        {
            var site = await _siteRepository.GetByIdAsync(created.ExtractionSiteId);
            var equipment = created.EquipmentId.HasValue
                ? await _equipmentRepository.GetByIdAsync(created.EquipmentId.Value)
                : null;

            await _eventBus.PublishAsync(new SafetyIncidentReportedIntegrationEvent
            {
                CompanyId = created.CompanyId,
                IncidentId = created.Id,
                ExtractionSiteId = created.ExtractionSiteId,
                SiteName = site?.Name ?? "Unknown Site",
                SiteLocation = site?.Location,
                EquipmentId = equipment?.Id,
                EquipmentName = equipment?.Name,
                EquipmentAssetTag = equipment?.AssetTag,
                Title = created.Title,
                Severity = created.Severity.ToString(),
                ReportedAtUtc = created.ReportedAtUtc
            });

            created.LogisticsNotified = true;
            created = await _repository.UpdateAsync(created);
        }

        return MapToDto(created);
    }

    public async Task<SafetyIncidentDto> UpdateStatusAsync(Guid id, UpdateSafetyIncidentStatusRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Safety incident {id} not found");

        if (!Enum.TryParse<IncidentStatus>(request.Status, out var status))
        {
            throw new ArgumentException($"Invalid status: {request.Status}");
        }

        var oldStatus = existing.Status;
        existing.Status = status;
        existing.UpdatedAt = DateTime.UtcNow;
        if (status is IncidentStatus.Resolved or IncidentStatus.Closed)
        {
            existing.ResolvedAtUtc ??= DateTime.UtcNow;
        }

        var updated = await _repository.UpdateAsync(existing);

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = updated.CompanyId,
            EntityType = nameof(SafetyIncident),
            EntityId = updated.Id,
            Action = "StatusChanged",
            OldValue = oldStatus.ToString(),
            NewValue = updated.Status.ToString()
        });

        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        var existing = await _repository.GetByIdAsync(id);
        await _repository.DeleteAsync(id);

        if (existing != null)
        {
            await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
            {
                CompanyId = existing.CompanyId,
                EntityType = nameof(SafetyIncident),
                EntityId = id,
                Action = "Deleted"
            });
        }
    }

    private static SafetyIncidentDto MapToDto(SafetyIncident incident)
    {
        return new SafetyIncidentDto
        {
            Id = incident.Id,
            ExtractionSiteId = incident.ExtractionSiteId,
            SiteName = incident.ExtractionSite?.Name,
            EquipmentId = incident.EquipmentId,
            EquipmentName = incident.Equipment?.Name,
            Title = incident.Title,
            Description = incident.Description,
            Severity = incident.Severity.ToString(),
            Status = incident.Status.ToString(),
            ReportedAtUtc = incident.ReportedAtUtc,
            ResolvedAtUtc = incident.ResolvedAtUtc,
            LogisticsNotified = incident.LogisticsNotified,
            RegulatoryClassification = incident.RegulatoryClassification.ToString(),
            IsLostTimeInjury = incident.IsLostTimeInjury,
            LostTimeDays = incident.LostTimeDays,
            RegulatoryReportNumber = incident.RegulatoryReportNumber
        };
    }
}
