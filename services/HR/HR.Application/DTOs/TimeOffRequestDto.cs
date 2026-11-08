namespace HR.Application.DTOs;

/// <summary>
/// Time Off Request Data Transfer Object
/// </summary>
public class TimeOffRequestDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Type { get; set; } = "Vacation";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Hours { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Notes { get; set; }
    public DateTime RequestedDate { get; set; }
    public DateTime? DecisionDate { get; set; }
    public decimal AnnualBalanceHours { get; set; }
}

public class CreateTimeOffRequestRequest
{
    public Guid EmployeeId { get; set; }
    public string Type { get; set; } = "Vacation";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Hours { get; set; }
    public string? Notes { get; set; }
}
