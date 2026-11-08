using HR.Application.DTOs;

namespace HR.Application.Services;

/// <summary>
/// Time off request service interface
/// </summary>
public interface ITimeOffService
{
    Task<IEnumerable<TimeOffRequestDto>> GetAllRequestsAsync();
    Task<IEnumerable<TimeOffRequestDto>> GetByEmployeeIdAsync(Guid employeeId);
    Task<TimeOffRequestDto> CreateRequestAsync(CreateTimeOffRequestRequest request);
    Task<TimeOffRequestDto> ApproveRequestAsync(Guid id);
    Task<TimeOffRequestDto> DenyRequestAsync(Guid id);
    Task DeleteRequestAsync(Guid id);
}
