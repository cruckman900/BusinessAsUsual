using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class EquipmentService : IEquipmentService
{
    private readonly IEquipmentRepository _repository;

    public EquipmentService(IEquipmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<EquipmentDto>> GetAllAsync()
    {
        var equipment = await _repository.GetAllAsync();
        return equipment.Select(MapToDto);
    }

    public async Task<EquipmentDto?> GetByIdAsync(Guid id)
    {
        var equipment = await _repository.GetByIdAsync(id);
        return equipment == null ? null : MapToDto(equipment);
    }

    public async Task<EquipmentDto> CreateAsync(CreateEquipmentRequest request)
    {
        Enum.TryParse<EquipmentType>(request.EquipmentType, out var type);
        Enum.TryParse<EquipmentStatus>(request.Status, out var status);

        var equipment = new Equipment
        {
            ExtractionSiteId = request.ExtractionSiteId,
            Name = request.Name,
            AssetTag = request.AssetTag,
            EquipmentType = type == default ? EquipmentType.HaulTruck : type,
            Status = status == default ? EquipmentStatus.Operational : status,
            Manufacturer = request.Manufacturer,
            Model = request.Model,
            LastInspectionDate = request.LastInspectionDate,
            NextInspectionDueDate = request.NextInspectionDueDate
        };

        var created = await _repository.CreateAsync(equipment);
        return MapToDto(created);
    }

    public async Task<EquipmentDto> UpdateAsync(Guid id, UpdateEquipmentRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Equipment {id} not found");

        Enum.TryParse<EquipmentType>(request.EquipmentType, out var type);
        Enum.TryParse<EquipmentStatus>(request.Status, out var status);

        existing.ExtractionSiteId = request.ExtractionSiteId;
        existing.Name = request.Name;
        existing.AssetTag = request.AssetTag;
        existing.EquipmentType = type == default ? existing.EquipmentType : type;
        existing.Status = status == default ? existing.Status : status;
        existing.Manufacturer = request.Manufacturer;
        existing.Model = request.Model;
        existing.LastInspectionDate = request.LastInspectionDate;
        existing.NextInspectionDueDate = request.NextInspectionDueDate;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static EquipmentDto MapToDto(Equipment equipment)
    {
        return new EquipmentDto
        {
            Id = equipment.Id,
            ExtractionSiteId = equipment.ExtractionSiteId,
            SiteName = equipment.ExtractionSite?.Name,
            Name = equipment.Name,
            AssetTag = equipment.AssetTag,
            EquipmentType = equipment.EquipmentType.ToString(),
            Status = equipment.Status.ToString(),
            Manufacturer = equipment.Manufacturer,
            Model = equipment.Model,
            LastInspectionDate = equipment.LastInspectionDate,
            NextInspectionDueDate = equipment.NextInspectionDueDate
        };
    }
}
