namespace HR.Domain.Entities;

/// <summary>
/// Represents a job applicant tracked through the recruiting pipeline.
/// </summary>
public class Applicant
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Tenant/company identifier for multi-tenant isolation
    /// </summary>
    public Guid CompanyId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public ApplicantStatus Status { get; set; } = ApplicantStatus.Applied;
    public DateTime AppliedDate { get; set; } = DateTime.UtcNow;
    public string Experience { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Resume { get; set; } = string.Empty;
}

public enum ApplicantStatus
{
    Applied,
    Screening,
    Interview,
    Offer,
    Hired,
    Rejected
}
