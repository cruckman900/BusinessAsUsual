using HR.Application.DTOs;

namespace HR.Application.Services;

/// <summary>
/// Applicant service interface
/// </summary>
public interface IApplicantService
{
    Task<IEnumerable<ApplicantDto>> GetAllApplicantsAsync();
    Task<ApplicantDto?> GetApplicantByIdAsync(Guid id);
    Task<ApplicantDto> CreateApplicantAsync(CreateApplicantRequest request);
    Task<ApplicantDto> UpdateApplicantAsync(Guid id, UpdateApplicantRequest request);
    Task DeleteApplicantAsync(Guid id);
}
