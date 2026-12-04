namespace Mining.Application.DTOs;

public class MaterialExtractionDto
{
    public Guid Id { get; set; }
    public Guid ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public double QuantityTons { get; set; }
    public string? GradeQuality { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ExtractedAtUtc { get; set; }
    public DateTime? ReadyForTransportAtUtc { get; set; }
    public DateTime? ShippedAtUtc { get; set; }
    public Guid? LogisticsShipmentRequestId { get; set; }
}

public class CreateMaterialExtractionRequest
{
    public Guid ExtractionSiteId { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public double QuantityTons { get; set; }
    public string? GradeQuality { get; set; }
}

public class UpdateMaterialExtractionStatusRequest
{
    /// <summary>One of: Extracted, Processing, ReadyForTransport, ShipmentRequested, Shipped.</summary>
    public string Status { get; set; } = string.Empty;
}
