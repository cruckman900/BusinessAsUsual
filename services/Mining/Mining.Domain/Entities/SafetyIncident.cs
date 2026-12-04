namespace Mining.Domain.Entities;

/// <summary>
/// A reported safety or equipment-failure incident at a site. High-severity
/// incidents publish an integration event so Logistics can react (equipment
/// recall / priority shipment of replacement parts or rescue equipment).
/// </summary>
public class SafetyIncident
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    public Guid? EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public IncidentSeverity Severity { get; set; } = IncidentSeverity.Low;
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;

    public DateTime ReportedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }

    /// <summary>True once the Mining module has published the integration event for this incident.</summary>
    public bool LogisticsNotified { get; set; }

    /// <summary>MSHA/OSHA-style regulatory classification (e.g. "Non-Reportable", "Reportable", "Fatality").</summary>
    public RegulatoryClassification RegulatoryClassification { get; set; } = RegulatoryClassification.NonReportable;

    /// <summary>True if this incident resulted in lost work time for the affected employee(s).</summary>
    public bool IsLostTimeInjury { get; set; }

    /// <summary>Number of work days lost, if <see cref="IsLostTimeInjury"/> is true.</summary>
    public int? LostTimeDays { get; set; }

    /// <summary>Optional external regulatory case/report number once filed with the agency.</summary>
    public string? RegulatoryReportNumber { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum RegulatoryClassification
{
    NonReportable,
    Reportable,
    LostTimeInjury,
    Fatality
}

public enum IncidentSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum IncidentStatus
{
    Reported,
    Investigating,
    Resolved,
    Closed
}
