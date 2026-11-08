namespace HR.Application.DTOs;

/// <summary>
/// Employee Demographics Data Transfer Object. Individual records are only used
/// internally for aggregation; the UI should only ever surface aggregate counts.
/// </summary>
public class EmployeeDemographicsDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string? Gender { get; set; }
    public string? EthnicityGroup { get; set; }
    public int? AgeRangeMin { get; set; }
    public int? AgeRangeMax { get; set; }
    public bool IsVeteran { get; set; }
    public bool HasDisability { get; set; }
}

/// <summary>
/// Aggregated diversity metrics safe for direct UI display.
/// </summary>
public class DiversityAggregateDto
{
    public int TotalEmployeesReporting { get; set; }
    public Dictionary<string, int> GenderBreakdown { get; set; } = new();
    public Dictionary<string, int> EthnicityBreakdown { get; set; } = new();
    public Dictionary<string, int> AgeRangeBreakdown { get; set; } = new();
    public int VeteranCount { get; set; }
    public int DisabilityCount { get; set; }
}
