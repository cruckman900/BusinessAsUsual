namespace HR.Domain.Entities;

/// <summary>
/// Optional, self-reported demographic data for an employee, used only for aggregate
/// diversity &amp; inclusion reporting. Never surfaced at the individual-employee level in the UI.
/// </summary>
public class EmployeeDemographics
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Tenant/company identifier for multi-tenant isolation
    /// </summary>
    public Guid CompanyId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string? Gender { get; set; }
    public string? EthnicityGroup { get; set; }
    public int? AgeRangeMin { get; set; }
    public int? AgeRangeMax { get; set; }
    public bool IsVeteran { get; set; }
    public bool HasDisability { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
