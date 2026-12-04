namespace BusinessAsUsual.Core.Events.Integration;

/// <summary>
/// Raised by Mining when a material batch is ready for transport (processed and
/// staged at the site). Logistics consumes this to create a shipment request.
/// </summary>
public sealed class MaterialReadyForTransportIntegrationEvent : IntegrationEvent
{
    public override string EventType => "mining.material.ready-for-transport";

    public Guid CompanyId { get; init; }
    public Guid ExtractionId { get; init; }
    public Guid ExtractionSiteId { get; init; }
    public string SiteName { get; init; } = string.Empty;
    public string? SiteLocation { get; init; }

    public string MaterialType { get; init; } = string.Empty;
    public double QuantityTons { get; init; }
    public string? GradeQuality { get; init; }

    public DateTime ReadyAtUtc { get; init; }
}
