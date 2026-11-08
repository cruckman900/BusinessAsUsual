namespace HR.Domain.Entities;

/// <summary>
/// Represents a compensation/salary record for an employee at a point in time.
/// </summary>
public class CompensationRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Tenant/company identifier for multi-tenant isolation
    /// </summary>
    public Guid CompanyId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public decimal AnnualSalary { get; set; }
    public string Currency { get; set; } = "USD";
    public CompensationChangeType ChangeType { get; set; } = CompensationChangeType.Hire;
    public string? Reason { get; set; }
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// True when this is the employee's current/active compensation record.
    /// </summary>
    public bool IsCurrent { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum CompensationChangeType
{
    Hire,
    MeritIncrease,
    Promotion,
    MarketAdjustment,
    Demotion,
    Other
}
