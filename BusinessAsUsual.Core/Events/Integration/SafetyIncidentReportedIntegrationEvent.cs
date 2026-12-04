namespace BusinessAsUsual.Core.Events.Integration;

/// <summary>
/// Raised by Mining when a high/critical-severity safety incident is reported.
/// Logistics consumes this to recall affected equipment shipments / dispatch
/// priority replacement parts or rescue equipment.
/// </summary>
public sealed class SafetyIncidentReportedIntegrationEvent : IntegrationEvent
{
    public override string EventType => "mining.safety.incident-reported";

    public Guid CompanyId { get; init; }
    public Guid IncidentId { get; init; }
    public Guid ExtractionSiteId { get; init; }
    public string SiteName { get; init; } = string.Empty;
    public string? SiteLocation { get; init; }

    public Guid? EquipmentId { get; init; }
    public string? EquipmentName { get; init; }
    public string? EquipmentAssetTag { get; init; }

    public string Title { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty; // Low/Medium/High/Critical
    public DateTime ReportedAtUtc { get; init; }
}
