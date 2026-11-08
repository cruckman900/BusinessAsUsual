namespace HR.Domain.Entities;

/// <summary>
/// Represents a paid-time-off / leave request for an employee.
/// </summary>
public class TimeOffRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Tenant/company identifier for multi-tenant isolation
    /// </summary>
    public Guid CompanyId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public TimeOffType Type { get; set; } = TimeOffType.Vacation;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Hours { get; set; }
    public TimeOffStatus Status { get; set; } = TimeOffStatus.Pending;
    public string? Notes { get; set; }
    public DateTime RequestedDate { get; set; } = DateTime.UtcNow;
    public DateTime? DecisionDate { get; set; }

    /// <summary>
    /// Employee's annual PTO balance in hours at time of request (used to compute remaining balance).
    /// </summary>
    public decimal AnnualBalanceHours { get; set; }
}

public enum TimeOffType
{
    Vacation,
    Sick,
    Personal,
    Bereavement,
    Unpaid,
    Other
}

public enum TimeOffStatus
{
    Pending,
    Approved,
    Denied,
    Cancelled
}
