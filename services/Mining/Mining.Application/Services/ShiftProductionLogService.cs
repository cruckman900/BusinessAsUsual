using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class ShiftProductionLogService : IShiftProductionLogService
{
    private readonly IShiftProductionLogRepository _repository;

    public ShiftProductionLogService(IShiftProductionLogRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<ShiftProductionLogDto>> GetAllAsync()
    {
        var logs = await _repository.GetAllAsync();
        return logs.Select(MapToDto);
    }

    public async Task<ShiftProductionLogDto?> GetByIdAsync(Guid id)
    {
        var log = await _repository.GetByIdAsync(id);
        return log == null ? null : MapToDto(log);
    }

    public async Task<IEnumerable<ShiftProductionLogDto>> GetBySiteIdAsync(Guid extractionSiteId)
    {
        var logs = await _repository.GetBySiteIdAsync(extractionSiteId);
        return logs.Select(MapToDto);
    }

    public async Task<ShiftProductionLogDto> CreateAsync(CreateShiftProductionLogRequest request)
    {
        Enum.TryParse<ShiftType>(request.ShiftType, out var shiftType);

        var log = new ShiftProductionLog
        {
            ExtractionSiteId = request.ExtractionSiteId,
            MaterialExtractionId = request.MaterialExtractionId,
            ShiftDate = request.ShiftDate,
            ShiftType = shiftType,
            CrewName = request.CrewName,
            MaterialType = request.MaterialType,
            QuantityTons = request.QuantityTons,
            ProcessedTons = request.ProcessedTons,
            SaleableTons = request.SaleableTons,
            GradeQuality = request.GradeQuality,
            Notes = request.Notes,
            LoggedAtUtc = DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(log);
        return MapToDto(created);
    }

    public async Task<ShiftProductionLogDto> UpdateAsync(Guid id, UpdateShiftProductionLogRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Shift production log {id} not found");

        Enum.TryParse<ShiftType>(request.ShiftType, out var shiftType);

        existing.MaterialExtractionId = request.MaterialExtractionId;
        existing.ShiftDate = request.ShiftDate;
        existing.ShiftType = shiftType;
        existing.CrewName = request.CrewName;
        existing.MaterialType = request.MaterialType;
        existing.QuantityTons = request.QuantityTons;
        existing.ProcessedTons = request.ProcessedTons;
        existing.SaleableTons = request.SaleableTons;
        existing.GradeQuality = request.GradeQuality;
        existing.Notes = request.Notes;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static ShiftProductionLogDto MapToDto(ShiftProductionLog log)
    {
        return new ShiftProductionLogDto
        {
            Id = log.Id,
            ExtractionSiteId = log.ExtractionSiteId,
            SiteName = log.ExtractionSite?.Name,
            MaterialExtractionId = log.MaterialExtractionId,
            ShiftDate = log.ShiftDate,
            ShiftType = log.ShiftType.ToString(),
            CrewName = log.CrewName,
            MaterialType = log.MaterialType,
            QuantityTons = log.QuantityTons,
            ProcessedTons = log.ProcessedTons,
            SaleableTons = log.SaleableTons,
            GradeQuality = log.GradeQuality,
            Notes = log.Notes,
            LoggedAtUtc = log.LoggedAtUtc,
            YieldRecoveryRatePercent = log.YieldRecoveryRatePercent
        };
    }
}
