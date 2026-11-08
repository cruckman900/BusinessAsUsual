using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Domain.Repositories;

namespace HR.Application.Services;

/// <summary>
/// Time off request service implementing business logic
/// </summary>
public class TimeOffService : ITimeOffService
{
    private readonly ITimeOffRequestRepository _repository;

    public TimeOffService(ITimeOffRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<TimeOffRequestDto>> GetAllRequestsAsync()
    {
        var requests = await _repository.GetAllAsync();
        return requests.Select(MapToDto);
    }

    public async Task<IEnumerable<TimeOffRequestDto>> GetByEmployeeIdAsync(Guid employeeId)
    {
        var requests = await _repository.GetByEmployeeIdAsync(employeeId);
        return requests.Select(MapToDto);
    }

    public async Task<TimeOffRequestDto> CreateRequestAsync(CreateTimeOffRequestRequest request)
    {
        if (!Enum.TryParse<TimeOffType>(request.Type, out var type))
        {
            type = TimeOffType.Vacation;
        }

        var timeOffRequest = new TimeOffRequest
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            Type = type,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Hours = request.Hours,
            Notes = request.Notes,
            Status = TimeOffStatus.Pending,
            RequestedDate = DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(timeOffRequest);
        return MapToDto(created);
    }

    public async Task<TimeOffRequestDto> ApproveRequestAsync(Guid id)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new InvalidOperationException($"TimeOffRequest {id} not found.");

        existing.Status = TimeOffStatus.Approved;
        existing.DecisionDate = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        return MapToDto(updated);
    }

    public async Task<TimeOffRequestDto> DenyRequestAsync(Guid id)
    {
        var existing = await _repository.GetByIdAsync(id)
            ?? throw new InvalidOperationException($"TimeOffRequest {id} not found.");

        existing.Status = TimeOffStatus.Denied;
        existing.DecisionDate = DateTime.UtcNow;

        var updated = await _repository.UpdateAsync(existing);
        return MapToDto(updated);
    }

    public async Task DeleteRequestAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    private static TimeOffRequestDto MapToDto(TimeOffRequest request)
    {
        return new TimeOffRequestDto
        {
            Id = request.Id,
            EmployeeId = request.EmployeeId,
            EmployeeName = request.Employee?.FullName ?? string.Empty,
            Type = request.Type.ToString(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Hours = request.Hours,
            Status = request.Status.ToString(),
            Notes = request.Notes,
            RequestedDate = request.RequestedDate,
            DecisionDate = request.DecisionDate,
            AnnualBalanceHours = request.AnnualBalanceHours
        };
    }
}
