namespace Mining.Domain.Entities;

/// <summary>
/// A batch of material (ore, coal, aggregate, etc.) extracted from a site and
/// staged for processing or transport. Publishing this as "ready for transport"
/// is what triggers Logistics to create a shipment request.
/// </summary>
public class MaterialExtraction
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    public string MaterialType { get; set; } = string.Empty; // e.g. "Iron Ore"
    public double QuantityTons { get; set; }
    public string? GradeQuality { get; set; } // e.g. "62% Fe"

    public MaterialExtractionStatus Status { get; set; } = MaterialExtractionStatus.Extracted;

    public DateTime ExtractedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadyForTransportAtUtc { get; set; }
    public DateTime? ShippedAtUtc { get; set; }

    /// <summary>Set once Logistics confirms a shipment request was created for this batch.</summary>
    public Guid? LogisticsShipmentRequestId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum MaterialExtractionStatus
{
    Extracted,
    Processing,
    ReadyForTransport,
    ShipmentRequested,
    Shipped
}
