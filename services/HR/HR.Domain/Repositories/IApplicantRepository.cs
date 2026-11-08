using HR.Domain.Entities;

namespace HR.Domain.Repositories;

/// <summary>
/// Repository interface for Applicant (recruiting pipeline) operations
/// </summary>
public interface IApplicantRepository
{
    Task<IEnumerable<Applicant>> GetAllAsync();
    Task<Applicant?> GetByIdAsync(Guid id);
    Task<Applicant> CreateAsync(Applicant applicant);
    Task<Applicant> UpdateAsync(Applicant applicant);
    Task DeleteAsync(Guid id);
}
