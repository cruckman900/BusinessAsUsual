using Mining.Application.DTOs;

namespace Mining.Application.Services;

public interface IPermitService
{
    Task<IEnumerable<PermitDto>> GetAllAsync();
    Task<PermitDto?> GetByIdAsync(Guid id);
    Task<PermitDto> CreateAsync(CreatePermitRequest request);
    Task<PermitDto> UpdateAsync(Guid id, UpdatePermitRequest request);
    Task DeleteAsync(Guid id);
}
