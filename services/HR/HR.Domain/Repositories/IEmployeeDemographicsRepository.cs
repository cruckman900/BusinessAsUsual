using HR.Domain.Entities;

namespace HR.Domain.Repositories;

/// <summary>
/// Repository interface for EmployeeDemographics operations
/// </summary>
public interface IEmployeeDemographicsRepository
{
    Task<IEnumerable<EmployeeDemographics>> GetAllAsync();
    Task<EmployeeDemographics?> GetByEmployeeIdAsync(Guid employeeId);
    Task<EmployeeDemographics> CreateAsync(EmployeeDemographics demographics);
    Task<EmployeeDemographics> UpdateAsync(EmployeeDemographics demographics);
    Task DeleteAsync(Guid id);
}
