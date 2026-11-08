namespace Finance.Domain.Entities;

/// <summary>Tenant-scoped payroll configuration (default rate, tax rate, deduction rate).</summary>
public class PayrollConfig
{
    public Guid CompanyId { get; set; }
    public decimal DefaultHourlyRate { get; set; } = 25m;
    public decimal TaxRate { get; set; } = 0.20m;
    public decimal DeductionRate { get; set; } = 0.05m;
}
