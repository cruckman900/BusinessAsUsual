using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Manages production targets and computes actual-vs-target variance by
/// aggregating <see cref="MaterialExtraction"/> tonnage for the same site and
/// material within the target's period window.
/// </summary>
public class ProductionTargetService : IProductionTargetService
{
    private readonly IProductionTargetRepository _repository;
    private readonly IMaterialExtractionRepository _extractionRepository;

    public ProductionTargetService(
        IProductionTargetRepository repository,
        IMaterialExtractionRepository extractionRepository)
    {
        _repository = repository;
        _extractionRepository = extractionRepository;
    }

    public async Task<IEnumerable<ProductionTargetDto>> GetAllAsync()
    {
        var targets = await _repository.GetAllAsync();
        var extractions = (await _extractionRepository.GetAllAsync()).ToList();
        return targets.Select(t => MapToDto(t, extractions));
    }

    public async Task<ProductionTargetDto?> GetByIdAsync(Guid id)
    {
        var target = await _repository.GetByIdAsync(id);
        if (target == null) return null;

        var extractions = (await _extractionRepository.GetAllAsync()).ToList();
        return MapToDto(target, extractions);
    }

    public async Task<IEnumerable<ProductionTargetDto>> GetBySiteIdAsync(Guid extractionSiteId)
    {
        var targets = await _repository.GetBySiteIdAsync(extractionSiteId);
        var extractions = (await _extractionRepository.GetAllAsync()).ToList();
        return targets.Select(t => MapToDto(t, extractions));
    }

    public async Task<ProductionTargetDto> CreateAsync(CreateProductionTargetRequest request)
    {
        Enum.TryParse<ProductionTargetPeriodType>(request.PeriodType, out var periodType);

        var target = new ProductionTarget
        {
            ExtractionSiteId = request.ExtractionSiteId,
            MaterialType = request.MaterialType,
            PeriodType = periodType,
            PeriodStartUtc = request.PeriodStartUtc,
            TargetTons = request.TargetTons
        };

        var created = await _repository.CreateAsync(target);
        var extractions = (await _extractionRepository.GetAllAsync()).ToList();
        return MapToDto(created, extractions);
    }

    public async Task<ProductionTargetDto> UpdateAsync(Guid id, UpdateProductionTargetRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Production target {id} not found");

        Enum.TryParse<ProductionTargetPeriodType>(request.PeriodType, out var periodType);

        existing.MaterialType = request.MaterialType;
        existing.PeriodType = periodType;
        existing.PeriodStartUtc = request.PeriodStartUtc;
        existing.TargetTons = request.TargetTons;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        var extractions = (await _extractionRepository.GetAllAsync()).ToList();
        return MapToDto(updated, extractions);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static DateTime GetPeriodEndUtc(ProductionTarget target)
    {
        return target.PeriodType switch
        {
            ProductionTargetPeriodType.Daily => target.PeriodStartUtc.AddDays(1),
            ProductionTargetPeriodType.Weekly => target.PeriodStartUtc.AddDays(7),
            ProductionTargetPeriodType.Monthly => target.PeriodStartUtc.AddMonths(1),
            _ => target.PeriodStartUtc.AddDays(1)
        };
    }

    private static ProductionTargetDto MapToDto(ProductionTarget target, List<MaterialExtraction> extractions)
    {
        var periodEnd = GetPeriodEndUtc(target);

        var actualTons = extractions
            .Where(e => e.ExtractionSiteId == target.ExtractionSiteId
                        && e.MaterialType == target.MaterialType
                        && e.ExtractedAtUtc >= target.PeriodStartUtc
                        && e.ExtractedAtUtc < periodEnd)
            .Sum(e => e.QuantityTons);

        var variance = actualTons - target.TargetTons;
        double? variancePercent = target.TargetTons > 0
            ? Math.Round(variance / target.TargetTons * 100, 2)
            : null;

        return new ProductionTargetDto
        {
            Id = target.Id,
            ExtractionSiteId = target.ExtractionSiteId,
            SiteName = target.ExtractionSite?.Name,
            MaterialType = target.MaterialType,
            PeriodType = target.PeriodType.ToString(),
            PeriodStartUtc = target.PeriodStartUtc,
            PeriodEndUtc = periodEnd,
            TargetTons = target.TargetTons,
            ActualTons = actualTons,
            VarianceTons = variance,
            VariancePercent = variancePercent
        };
    }
}
