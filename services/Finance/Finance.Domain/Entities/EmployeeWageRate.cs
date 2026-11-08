namespace Finance.Domain.Entities;

/// <summary>Per-employee hourly wage rate, keyed by EmployeeId within a tenant.</summary>
public class EmployeeWageRate
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public Guid CompanyId { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public decimal HourlyRate { get; set; }
}
