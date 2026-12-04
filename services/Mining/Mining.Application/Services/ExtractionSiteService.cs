using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class ExtractionSiteService : IExtractionSiteService
{
    private readonly IExtractionSiteRepository _repository;

    public ExtractionSiteService(IExtractionSiteRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<ExtractionSiteDto>> GetAllAsync()
    {
        var sites = await _repository.GetAllAsync();
        return sites.Select(MapToDto);
    }

    public async Task<ExtractionSiteDto?> GetByIdAsync(Guid id)
    {
        var site = await _repository.GetByIdAsync(id);
        return site == null ? null : MapToDto(site);
    }

    public async Task<ExtractionSiteDto> CreateAsync(CreateExtractionSiteRequest request)
    {
        Enum.TryParse<SiteType>(request.SiteType, out var siteType);
        Enum.TryParse<SiteStatus>(request.Status, out var status);

        var site = new ExtractionSite
        {
            Name = request.Name,
            Code = request.Code,
            SiteType = siteType == default ? SiteType.OpenPit : siteType,
            Status = status == default ? SiteStatus.Active : status,
            Location = request.Location,
            Region = request.Region,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            PrimaryMaterial = request.PrimaryMaterial,
            EstimatedReserveTons = request.EstimatedReserveTons,
            OpenedDate = request.OpenedDate
        };

        var created = await _repository.CreateAsync(site);
        return MapToDto(created);
    }

    public async Task<ExtractionSiteDto> UpdateAsync(Guid id, UpdateExtractionSiteRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Extraction site {id} not found");

        Enum.TryParse<SiteType>(request.SiteType, out var siteType);
        Enum.TryParse<SiteStatus>(request.Status, out var status);

        existing.Name = request.Name;
        existing.Code = request.Code;
        existing.SiteType = siteType == default ? existing.SiteType : siteType;
        existing.Status = status == default ? existing.Status : status;
        existing.Location = request.Location;
        existing.Region = request.Region;
        existing.Latitude = request.Latitude;
        existing.Longitude = request.Longitude;
        existing.PrimaryMaterial = request.PrimaryMaterial;
        existing.EstimatedReserveTons = request.EstimatedReserveTons;
        existing.OpenedDate = request.OpenedDate;
        existing.ClosedDate = request.ClosedDate;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static ExtractionSiteDto MapToDto(ExtractionSite site)
    {
        return new ExtractionSiteDto
        {
            Id = site.Id,
            Name = site.Name,
            Code = site.Code,
            SiteType = site.SiteType.ToString(),
            Status = site.Status.ToString(),
            Location = site.Location,
            Region = site.Region,
            Latitude = site.Latitude,
            Longitude = site.Longitude,
            PrimaryMaterial = site.PrimaryMaterial,
            EstimatedReserveTons = site.EstimatedReserveTons,
            OpenedDate = site.OpenedDate,
            ClosedDate = site.ClosedDate,
            ActiveEquipmentCount = site.Equipment?.Count(e => e.Status == Domain.Entities.EquipmentStatus.Operational) ?? 0,
            OpenIncidentCount = site.SafetyIncidents?.Count(i => i.Status != Domain.Entities.IncidentStatus.Closed && i.Status != Domain.Entities.IncidentStatus.Resolved) ?? 0
        };
    }
}
