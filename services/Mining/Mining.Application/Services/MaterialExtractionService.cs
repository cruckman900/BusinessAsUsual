using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

/// <summary>
/// Manages extracted material batches. When a batch transitions to
/// <see cref="MaterialExtractionStatus.ReadyForTransport"/> this service
/// publishes <see cref="MaterialReadyForTransportIntegrationEvent"/> so the
/// Logistics module can create a shipment request without Mining knowing
/// anything about Logistics.
/// </summary>
public class MaterialExtractionService : IMaterialExtractionService
{
    private readonly IMaterialExtractionRepository _repository;
    private readonly IExtractionSiteRepository _siteRepository;
    private readonly IEventBus _eventBus;

    public MaterialExtractionService(
        IMaterialExtractionRepository repository,
        IExtractionSiteRepository siteRepository,
        IEventBus eventBus)
    {
        _repository = repository;
        _siteRepository = siteRepository;
        _eventBus = eventBus;
    }

    public async Task<IEnumerable<MaterialExtractionDto>> GetAllAsync()
    {
        var extractions = await _repository.GetAllAsync();
        return extractions.Select(MapToDto);
    }

    public async Task<MaterialExtractionDto?> GetByIdAsync(Guid id)
    {
        var extraction = await _repository.GetByIdAsync(id);
        return extraction == null ? null : MapToDto(extraction);
    }

    public async Task<MaterialExtractionDto> CreateAsync(CreateMaterialExtractionRequest request)
    {
        var extraction = new MaterialExtraction
        {
            ExtractionSiteId = request.ExtractionSiteId,
            MaterialType = request.MaterialType,
            QuantityTons = request.QuantityTons,
            GradeQuality = request.GradeQuality,
            Status = MaterialExtractionStatus.Extracted,
            ExtractedAtUtc = DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(extraction);
        return MapToDto(created);
    }

    public async Task<MaterialExtractionDto> UpdateStatusAsync(Guid id, UpdateMaterialExtractionStatusRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Material extraction {id} not found");

        if (!Enum.TryParse<MaterialExtractionStatus>(request.Status, out var newStatus))
        {
            throw new ArgumentException($"Invalid status: {request.Status}");
        }

        var wasReadyForTransport = existing.Status == MaterialExtractionStatus.ReadyForTransport;
        existing.Status = newStatus;
        existing.UpdatedAt = DateTime.UtcNow;

        if (newStatus == MaterialExtractionStatus.ReadyForTransport && !wasReadyForTransport)
        {
            existing.ReadyForTransportAtUtc = DateTime.UtcNow;
        }
        else if (newStatus == MaterialExtractionStatus.Shipped)
        {
            existing.ShippedAtUtc = DateTime.UtcNow;
        }

        var updated = await _repository.UpdateAsync(existing);

        // Fire the cross-module event once the batch is staged and ready to move.
        if (newStatus == MaterialExtractionStatus.ReadyForTransport && !wasReadyForTransport)
        {
            var site = await _siteRepository.GetByIdAsync(updated.ExtractionSiteId);

            await _eventBus.PublishAsync(new MaterialReadyForTransportIntegrationEvent
            {
                CompanyId = updated.CompanyId,
                ExtractionId = updated.Id,
                ExtractionSiteId = updated.ExtractionSiteId,
                SiteName = site?.Name ?? "Unknown Site",
                SiteLocation = site?.Location,
                MaterialType = updated.MaterialType,
                QuantityTons = updated.QuantityTons,
                GradeQuality = updated.GradeQuality,
                ReadyAtUtc = updated.ReadyForTransportAtUtc ?? DateTime.UtcNow
            });
        }

        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static MaterialExtractionDto MapToDto(MaterialExtraction extraction)
    {
        return new MaterialExtractionDto
        {
            Id = extraction.Id,
            ExtractionSiteId = extraction.ExtractionSiteId,
            SiteName = extraction.ExtractionSite?.Name,
            MaterialType = extraction.MaterialType,
            QuantityTons = extraction.QuantityTons,
            GradeQuality = extraction.GradeQuality,
            Status = extraction.Status.ToString(),
            ExtractedAtUtc = extraction.ExtractedAtUtc,
            ReadyForTransportAtUtc = extraction.ReadyForTransportAtUtc,
            ShippedAtUtc = extraction.ShippedAtUtc,
            LogisticsShipmentRequestId = extraction.LogisticsShipmentRequestId
        };
    }
}
