namespace Mining.Application.DTOs;

public class SafetyIncidentDto
{
    public Guid Id { get; set; }
    public Guid ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public Guid? EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ReportedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public bool LogisticsNotified { get; set; }
    public string RegulatoryClassification { get; set; } = string.Empty;
    public bool IsLostTimeInjury { get; set; }
    public int? LostTimeDays { get; set; }
    public string? RegulatoryReportNumber { get; set; }
}

public class CreateSafetyIncidentRequest
{
    public Guid ExtractionSiteId { get; set; }
    public Guid? EquipmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Severity { get; set; } = "Low";
    public string RegulatoryClassification { get; set; } = "NonReportable";
    public bool IsLostTimeInjury { get; set; }
    public int? LostTimeDays { get; set; }
    public string? RegulatoryReportNumber { get; set; }
}

public class UpdateSafetyIncidentStatusRequest
{
    /// <summary>One of: Reported, Investigating, Resolved, Closed.</summary>
    public string Status { get; set; } = string.Empty;
}
