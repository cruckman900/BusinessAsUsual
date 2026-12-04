using Mining.Application.DTOs;
using Mining.Domain.Entities;
using Mining.Domain.Repositories;

namespace Mining.Application.Services;

public class PermitService : IPermitService
{
    private readonly IPermitRepository _repository;
    private readonly IMiningAuditLogRepository _auditLogRepository;

    public PermitService(IPermitRepository repository, IMiningAuditLogRepository auditLogRepository)
    {
        _repository = repository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IEnumerable<PermitDto>> GetAllAsync()
    {
        var permits = await _repository.GetAllAsync();
        return permits.Select(MapToDto);
    }

    public async Task<PermitDto?> GetByIdAsync(Guid id)
    {
        var permit = await _repository.GetByIdAsync(id);
        return permit == null ? null : MapToDto(permit);
    }

    public async Task<PermitDto> CreateAsync(CreatePermitRequest request)
    {
        Enum.TryParse<PermitType>(request.PermitType, out var permitType);
        Enum.TryParse<PermitStatus>(request.Status, out var status);

        var permit = new Permit
        {
            ExtractionSiteId = request.ExtractionSiteId,
            Name = request.Name,
            PermitNumber = request.PermitNumber,
            PermitType = permitType == default ? PermitType.Operating : permitType,
            IssuingAuthority = request.IssuingAuthority,
            IssuedDate = request.IssuedDate,
            ExpirationDate = request.ExpirationDate,
            Status = status == default ? PermitStatus.Active : status,
            Notes = request.Notes
        };

        var created = await _repository.CreateAsync(permit);

        await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
        {
            CompanyId = created.CompanyId,
            EntityType = nameof(Permit),
            EntityId = created.Id,
            Action = "Created",
            NewValue = $"{created.Name} expires {created.ExpirationDate:d}"
        });

        return MapToDto(created);
    }

    public async Task<PermitDto> UpdateAsync(Guid id, UpdatePermitRequest request)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Permit {id} not found");

        Enum.TryParse<PermitType>(request.PermitType, out var permitType);
        Enum.TryParse<PermitStatus>(request.Status, out var status);
        var oldStatus = existing.Status;

        existing.ExtractionSiteId = request.ExtractionSiteId;
        existing.Name = request.Name;
        existing.PermitNumber = request.PermitNumber;
        existing.PermitType = permitType == default ? existing.PermitType : permitType;
        existing.IssuingAuthority = request.IssuingAuthority;
        existing.IssuedDate = request.IssuedDate;
        existing.ExpirationDate = request.ExpirationDate;
        existing.Status = status == default ? existing.Status : status;
        existing.Notes = request.Notes;
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);

        if (oldStatus != updated.Status)
        {
            await _auditLogRepository.CreateAsync(new MiningAuditLogEntry
            {
                CompanyId = updated.CompanyId,
                EntityType = nameof(Permit),
                EntityId = updated.Id,
                Action = "StatusChanged",
                OldValue = oldStatus.ToString(),
                NewValue = updated.Status.ToString()
            });
        }

        return MapToDto(updated);
    }

    public async Task DeleteAsync(Guid id) => await _repository.DeleteAsync(id);

    private static PermitDto MapToDto(Permit permit)
    {
        return new PermitDto
        {
            Id = permit.Id,
            ExtractionSiteId = permit.ExtractionSiteId,
            SiteName = permit.ExtractionSite?.Name,
            Name = permit.Name,
            PermitNumber = permit.PermitNumber,
            PermitType = permit.PermitType.ToString(),
            IssuingAuthority = permit.IssuingAuthority,
            IssuedDate = permit.IssuedDate,
            ExpirationDate = permit.ExpirationDate,
            Status = permit.Status.ToString(),
            Notes = permit.Notes,
            DaysUntilExpiration = (int)(permit.ExpirationDate.Date - DateTime.UtcNow.Date).TotalDays
        };
    }
}
