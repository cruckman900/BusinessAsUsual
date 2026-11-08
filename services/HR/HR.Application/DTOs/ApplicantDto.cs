namespace HR.Application.DTOs;

/// <summary>
/// Applicant Data Transfer Object
/// </summary>
public class ApplicantDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Status { get; set; } = "Applied";
    public DateTime AppliedDate { get; set; }
    public string Experience { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Resume { get; set; } = string.Empty;
}

public class CreateApplicantRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Status { get; set; } = "Applied";
    public DateTime? AppliedDate { get; set; }
    public string Experience { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Resume { get; set; } = string.Empty;
}

public class UpdateApplicantRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Status { get; set; } = "Applied";
    public string Experience { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Resume { get; set; } = string.Empty;
}
