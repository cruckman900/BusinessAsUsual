using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class EquipmentUtilizationService : IEquipmentUtilizationService
{
    private readonly IEquipmentUtilizationRepository _repository;

    public EquipmentUtilizationService(IEquipmentUtilizationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<EquipmentUtilizationReadingDto>> GetAllAsync()
    {
        var readings = await _repository.GetAllAsync();
        return readings.Select(MapToDto);
    }

    public async Task<IEnumerable<EquipmentUtilizationReadingDto>> GetByEquipmentIdAsync(Guid equipmentId)
    {
        var readings = await _repository.GetByEquipmentIdAsync(equipmentId);
        return readings.Select(MapToDto);
    }

    public async Task<EquipmentUtilizationReadingDto> CreateAsync(CreateEquipmentUtilizationReadingRequest request)
    {
        Enum.TryParse<UtilizationMetricType>(request.MetricType, out var metricType);

        var reading = new EquipmentUtilizationReading
        {
            EquipmentId = request.EquipmentId,
            MetricType = metricType,
            Value = request.Value,
            RecordedAtUtc = request.RecordedAtUtc ?? DateTime.UtcNow,
            RecordedBy = request.RecordedBy
        };

        var created = await _repository.CreateAsync(reading);
        return MapToDto(created);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static EquipmentUtilizationReadingDto MapToDto(EquipmentUtilizationReading reading)
    {
        return new EquipmentUtilizationReadingDto
        {
            Id = reading.Id,
            EquipmentId = reading.EquipmentId,
            EquipmentName = reading.Equipment?.Name,
            MetricType = reading.MetricType.ToString(),
            Value = reading.Value,
            RecordedAtUtc = reading.RecordedAtUtc,
            RecordedBy = reading.RecordedBy
        };
    }
}
