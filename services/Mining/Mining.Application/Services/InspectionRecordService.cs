using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Manages equipment inspection history. Each new inspection also updates the
/// legacy Equipment.LastInspectionDate/NextInspectionDueDate fields so existing
/// Equipment list views stay in sync without needing a join.
/// </summary>
public class InspectionRecordService : IInspectionRecordService
{
    private readonly IInspectionRecordRepository _repository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IMiningAuditLogRepository _auditLogRepository;

    public InspectionRecordService(
        IInspectionRecordRepository repository,
        IEquipmentRepository equipmentRepository,
        IMiningAuditLogRepository auditLogRepository)
    {
        _repository = repository;
        _equipmentRepository = equipmentRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IEnumerable<InspectionRecordDto>> GetAllAsync()
    {
        var records = await _repository.GetAllAsync();
        return records.Select(MapToDto);
    }

    public async Task<IEnumerable<InspectionRecordDto>> GetByEquipmentIdAsync(Guid equipmentId)
    {
        var records = await _repository.GetByEquipmentIdAsync(equipmentId);
        return records.Select(MapToDto);
    }

    public async Task<InspectionRecordDto> CreateAsync(CreateInspectionRecordRequest request)
    {
        Enum.TryParse<InspectionResult>(request.Result, out var result);

        var record = new InspectionRecord
        {
            EquipmentId = request.EquipmentId,
            InspectorName = request.InspectorName,
            InspectionDate = request.InspectionDate,
            Result = result,
            ChecklistSummary = request.ChecklistSummary,
            Notes = request.Notes,
            NextInspectionDueDate = request.NextInspectionDueDate
        };

        var created = await _repository.CreateAsync(record);

        var equipment = await _equipmentRepository.GetByIdAsync(request.EquipmentId);
        if (equipment != null)
        {
            equipment.LastInspectionDate = created.InspectionDate;
            equipment.NextInspectionDueDate = created.NextInspectionDueDate ?? equipment.NextInspectionDueDate;
            equipment.UpdatedAt = DateTime.UtcNow;
            await _equipmentRepository.UpdateAsync(equipment);
        }

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = created.CompanyId,
            EntityType = nameof(InspectionRecord),
            EntityId = created.Id,
            Action = "Created",
            NewValue = $"Result={created.Result}, Equipment={created.EquipmentId}"
        });

        return MapToDto(created);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    private static InspectionRecordDto MapToDto(InspectionRecord record)
    {
        return new InspectionRecordDto
        {
            Id = record.Id,
            EquipmentId = record.EquipmentId,
            EquipmentName = record.Equipment?.Name,
            InspectorName = record.InspectorName,
            InspectionDate = record.InspectionDate,
            Result = record.Result.ToString(),
            ChecklistSummary = record.ChecklistSummary,
            Notes = record.Notes,
            NextInspectionDueDate = record.NextInspectionDueDate
        };
    }
}
