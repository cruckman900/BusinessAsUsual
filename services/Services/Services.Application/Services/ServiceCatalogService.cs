using Services.Domain.Interfaces;

namespace Services.Application.Services;

/// <summary>
/// Repository-backed implementation of IServiceService for shell/UI environments.
/// Surfaces real seeded Service Catalog data instead of the empty <see cref="MockServiceService"/>.
/// </summary>
public class ServiceCatalogService : IServiceService
{
    private readonly IServiceRepository _repository;

    public ServiceCatalogService(IServiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<DTOs.ServiceDto>> GetAllServicesAsync()
    {
        var services = await _repository.GetAllAsync();
        return services.Select(MapToDto);
    }

    public async Task<DTOs.ServiceDto?> GetServiceByIdAsync(Guid id)
    {
        var service = await _repository.GetByIdAsync(id);
        return service == null ? null : MapToDto(service);
    }

    public async Task<DTOs.ServiceDto> CreateServiceAsync(DTOs.ServiceDto service)
    {
        var entity = new Domain.Entities.Service
        {
            Id = service.Id == Guid.Empty ? Guid.NewGuid() : service.Id,
            Name = service.Name,
            Description = service.Description,
            BasePrice = service.BasePrice,
            IsActive = service.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(entity);
        return MapToDto(created);
    }

    public async Task<DTOs.ServiceDto> UpdateServiceAsync(Guid id, DTOs.ServiceDto service)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null)
            throw new InvalidOperationException($"Service with ID {id} not found");

        existing.Name = service.Name;
        existing.Description = service.Description;
        existing.BasePrice = service.BasePrice;
        existing.IsActive = service.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(existing);
        return MapToDto(existing);
    }

    public async Task<bool> DeleteServiceAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
        return true;
    }

    private static DTOs.ServiceDto MapToDto(Domain.Entities.Service service) => new()
    {
        Id = service.Id,
        Name = service.Name,
        Description = service.Description,
        BasePrice = service.BasePrice,
        IsActive = service.IsActive
    };
}
