namespace HR.Application.DTOs;

/// <summary>
/// Compensation Record Data Transfer Object
/// </summary>
public class CompensationRecordDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public decimal AnnualSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public string ChangeType { get; set; } = "Hire";
    public string? Reason { get; set; }
    public DateTime EffectiveDate { get; set; }
    public bool IsCurrent { get; set; }
}

public class CreateCompensationRecordRequest
{
    public Guid EmployeeId { get; set; }
    public decimal AnnualSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public string ChangeType { get; set; } = "Hire";
    public string? Reason { get; set; }
    public DateTime? EffectiveDate { get; set; }
}
