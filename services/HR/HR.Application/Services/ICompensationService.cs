using HR.Application.DTOs;

namespace HR.Application.Services;

/// <summary>
/// Compensation service interface
/// </summary>
public interface ICompensationService
{
    Task<IEnumerable<CompensationRecordDto>> GetAllRecordsAsync();
    Task<IEnumerable<CompensationRecordDto>> GetByEmployeeIdAsync(Guid employeeId);
    Task<CompensationRecordDto> CreateRecordAsync(CreateCompensationRecordRequest request);
    Task DeleteRecordAsync(Guid id);
}
