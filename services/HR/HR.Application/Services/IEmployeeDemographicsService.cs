using HR.Application.DTOs;

namespace HR.Application.Services;

/// <summary>
/// Employee demographics service interface. Provides aggregate-only reporting to keep
/// individual demographic data from being surfaced in the UI.
/// </summary>
public interface IEmployeeDemographicsService
{
    Task<DiversityAggregateDto> GetAggregateAsync();
    Task<EmployeeDemographicsDto> UpsertAsync(Guid employeeId, EmployeeDemographicsDto dto);
}
