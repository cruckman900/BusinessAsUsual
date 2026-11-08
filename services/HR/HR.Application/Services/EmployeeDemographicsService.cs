using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Domain.Repositories;

namespace HR.Application.Services;

/// <summary>
/// Employee demographics service implementing aggregate-only reporting logic
/// </summary>
public class EmployeeDemographicsService : IEmployeeDemographicsService
{
    private readonly IEmployeeDemographicsRepository _repository;

    public EmployeeDemographicsService(IEmployeeDemographicsRepository repository)
    {
        _repository = repository;
    }

    public async Task<DiversityAggregateDto> GetAggregateAsync()
    {
        var all = (await _repository.GetAllAsync()).ToList();

        var aggregate = new DiversityAggregateDto
        {
            TotalEmployeesReporting = all.Count,
            VeteranCount = all.Count(d => d.IsVeteran),
            DisabilityCount = all.Count(d => d.HasDisability)
        };

        aggregate.GenderBreakdown = all
            .Where(d => !string.IsNullOrEmpty(d.Gender))
            .GroupBy(d => d.Gender!)
            .ToDictionary(g => g.Key, g => g.Count());

        aggregate.EthnicityBreakdown = all
            .Where(d => !string.IsNullOrEmpty(d.EthnicityGroup))
            .GroupBy(d => d.EthnicityGroup!)
            .ToDictionary(g => g.Key, g => g.Count());

        aggregate.AgeRangeBreakdown = all
            .Where(d => d.AgeRangeMin.HasValue && d.AgeRangeMax.HasValue)
            .GroupBy(d => $"{d.AgeRangeMin}-{d.AgeRangeMax}")
            .ToDictionary(g => g.Key, g => g.Count());

        return aggregate;
    }

    public async Task<EmployeeDemographicsDto> UpsertAsync(Guid employeeId, EmployeeDemographicsDto dto)
    {
        var existing = await _repository.GetByEmployeeIdAsync(employeeId);

        var entity = new EmployeeDemographics
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            EmployeeId = employeeId,
            Gender = dto.Gender,
            EthnicityGroup = dto.EthnicityGroup,
            AgeRangeMin = dto.AgeRangeMin,
            AgeRangeMax = dto.AgeRangeMax,
            IsVeteran = dto.IsVeteran,
            HasDisability = dto.HasDisability
        };

        var saved = existing == null
            ? await _repository.CreateAsync(entity)
            : await _repository.UpdateAsync(entity);

        return MapToDto(saved);
    }

    private static EmployeeDemographicsDto MapToDto(EmployeeDemographics demographics)
    {
        return new EmployeeDemographicsDto
        {
            Id = demographics.Id,
            EmployeeId = demographics.EmployeeId,
            Gender = demographics.Gender,
            EthnicityGroup = demographics.EthnicityGroup,
            AgeRangeMin = demographics.AgeRangeMin,
            AgeRangeMax = demographics.AgeRangeMax,
            IsVeteran = demographics.IsVeteran,
            HasDisability = demographics.HasDisability
        };
    }
}
