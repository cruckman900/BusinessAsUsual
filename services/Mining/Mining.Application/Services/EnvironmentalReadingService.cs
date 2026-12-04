using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class EnvironmentalReadingService : IEnvironmentalReadingService
{
    private readonly IEnvironmentalReadingRepository _repository;
    private readonly IMiningAuditLogRepository _auditLogRepository;

    public EnvironmentalReadingService(
        IEnvironmentalReadingRepository repository,
        IMiningAuditLogRepository auditLogRepository)
    {
        _repository = repository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IEnumerable<EnvironmentalReadingDto>> GetAllAsync()
    {
        var readings = await _repository.GetAllAsync();
        return readings.Select(MapToDto);
    }

    public async Task<EnvironmentalReadingDto?> GetByIdAsync(Guid id)
    {
        var reading = await _repository.GetByIdAsync(id);
        return reading == null ? null : MapToDto(reading);
    }

    public async Task<EnvironmentalReadingDto> CreateAsync(CreateEnvironmentalReadingRequest request)
    {
        Enum.TryParse<EnvironmentalReadingType>(request.ReadingType, out var readingType);

        var reading = new EnvironmentalReading
        {
            ExtractionSiteId = request.ExtractionSiteId,
            ReadingType = readingType == default ? EnvironmentalReadingType.AirQuality : readingType,
            Value = request.Value,
            Unit = request.Unit,
            ThresholdValue = request.ThresholdValue,
            IsExceedance = request.ThresholdValue.HasValue && request.Value > request.ThresholdValue.Value,
            Notes = request.Notes,
            RecordedBy = request.RecordedBy,
            RecordedAtUtc = request.RecordedAtUtc ?? DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(reading);

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = created.CompanyId,
            EntityType = nameof(EnvironmentalReading),
            EntityId = created.Id,
            Action = "Created",
            NewValue = $"{created.ReadingType}={created.Value}{created.Unit}" + (created.IsExceedance ? " (EXCEEDANCE)" : string.Empty)
        });

        return MapToDto(created);
    }

    public async Task<EnvironmentalReadingDto> UpdateAsync(Guid id, UpdateEnvironmentalReadingRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Environmental reading {id} not found");

        Enum.TryParse<EnvironmentalReadingType>(request.ReadingType, out var readingType);

        existing.ExtractionSiteId = request.ExtractionSiteId;
        existing.ReadingType = readingType == default ? existing.ReadingType : readingType;
        existing.Value = request.Value;
        existing.Unit = request.Unit;
        existing.ThresholdValue = request.ThresholdValue;
        existing.IsExceedance = request.ThresholdValue.HasValue && request.Value > request.ThresholdValue.Value;
        existing.Notes = request.Notes;
        existing.RecordedBy = request.RecordedBy;
        existing.RecordedAtUtc = request.RecordedAtUtc ?? existing.RecordedAtUtc;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static EnvironmentalReadingDto MapToDto(EnvironmentalReading reading)
    {
        return new EnvironmentalReadingDto
        {
            Id = reading.Id,
            ExtractionSiteId = reading.ExtractionSiteId,
            SiteName = reading.ExtractionSite?.Name,
            ReadingType = reading.ReadingType.ToString(),
            Value = reading.Value,
            Unit = reading.Unit,
            ThresholdValue = reading.ThresholdValue,
            IsExceedance = reading.IsExceedance,
            Notes = reading.Notes,
            RecordedBy = reading.RecordedBy,
            RecordedAtUtc = reading.RecordedAtUtc
        };
    }
}
