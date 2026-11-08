using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Domain.Repositories;

namespace HR.Application.Services;

/// <summary>
/// Compensation service implementing business logic
/// </summary>
public class CompensationService : ICompensationService
{
    private readonly ICompensationRepository _repository;

    public CompensationService(ICompensationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<CompensationRecordDto>> GetAllRecordsAsync()
    {
        var records = await _repository.GetAllAsync();
        return records.Select(MapToDto);
    }

    public async Task<IEnumerable<CompensationRecordDto>> GetByEmployeeIdAsync(Guid employeeId)
    {
        var records = await _repository.GetByEmployeeIdAsync(employeeId);
        return records.Select(MapToDto);
    }

    public async Task<CompensationRecordDto> CreateRecordAsync(CreateCompensationRecordRequest request)
    {
        if (!Enum.TryParse<CompensationChangeType>(request.ChangeType, out var changeType))
        {
            changeType = CompensationChangeType.Hire;
        }

        var record = new CompensationRecord
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            AnnualSalary = request.AnnualSalary,
            Currency = request.Currency,
            ChangeType = changeType,
            Reason = request.Reason,
            EffectiveDate = request.EffectiveDate ?? DateTime.UtcNow,
            IsCurrent = true
        };

        var created = await _repository.CreateAsync(record);
        return MapToDto(created);
    }

    public async Task DeleteRecordAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    private static CompensationRecordDto MapToDto(CompensationRecord record)
    {
        return new CompensationRecordDto
        {
            Id = record.Id,
            EmployeeId = record.EmployeeId,
            EmployeeName = record.Employee?.FullName ?? string.Empty,
            AnnualSalary = record.AnnualSalary,
            Currency = record.Currency,
            ChangeType = record.ChangeType.ToString(),
            Reason = record.Reason,
            EffectiveDate = record.EffectiveDate,
            IsCurrent = record.IsCurrent
        };
    }
}
