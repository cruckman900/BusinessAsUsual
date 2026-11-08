using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Domain.Repositories;

namespace HR.Application.Services;

/// <summary>
/// Applicant service implementing business logic
/// </summary>
public class ApplicantService : IApplicantService
{
    private readonly IApplicantRepository _repository;

    public ApplicantService(IApplicantRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<ApplicantDto>> GetAllApplicantsAsync()
    {
        var applicants = await _repository.GetAllAsync();
        return applicants.Select(MapToDto);
    }

    public async Task<ApplicantDto?> GetApplicantByIdAsync(Guid id)
    {
        var applicant = await _repository.GetByIdAsync(id);
        return applicant == null ? null : MapToDto(applicant);
    }

    public async Task<ApplicantDto> CreateApplicantAsync(CreateApplicantRequest request)
    {
        if (!Enum.TryParse<ApplicantStatus>(request.Status, out var status))
        {
            status = ApplicantStatus.Applied;
        }

        var applicant = new Applicant
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Email = request.Email,
            Position = request.Position,
            Status = status,
            AppliedDate = request.AppliedDate ?? DateTime.UtcNow,
            Experience = request.Experience,
            Phone = request.Phone,
            Resume = request.Resume
        };

        var created = await _repository.CreateAsync(applicant);
        return MapToDto(created);
    }

    public async Task<ApplicantDto> UpdateApplicantAsync(Guid id, UpdateApplicantRequest request)
    {
        if (!Enum.TryParse<ApplicantStatus>(request.Status, out var status))
        {
            status = ApplicantStatus.Applied;
        }

        var applicant = new Applicant
        {
            Id = id,
            Name = request.Name,
            Email = request.Email,
            Position = request.Position,
            Status = status,
            Experience = request.Experience,
            Phone = request.Phone,
            Resume = request.Resume
        };

        var updated = await _repository.UpdateAsync(applicant);
        return MapToDto(updated);
    }

    public async Task DeleteApplicantAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    private static ApplicantDto MapToDto(Applicant applicant)
    {
        return new ApplicantDto
        {
            Id = applicant.Id,
            Name = applicant.Name,
            Email = applicant.Email,
            Position = applicant.Position,
            Status = applicant.Status.ToString(),
            AppliedDate = applicant.AppliedDate,
            Experience = applicant.Experience,
            Phone = applicant.Phone,
            Resume = applicant.Resume
        };
    }
}
