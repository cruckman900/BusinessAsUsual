namespace Mining.Application.DTOs;

public class ExtractionSiteDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string SiteType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Region { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? PrimaryMaterial { get; set; }
    public double? EstimatedReserveTons { get; set; }
    public DateTime? OpenedDate { get; set; }
    public DateTime? ClosedDate { get; set; }
    public int ActiveEquipmentCount { get; set; }
    public int OpenIncidentCount { get; set; }
}

public class CreateExtractionSiteRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string SiteType { get; set; } = "OpenPit";
    public string Status { get; set; } = "Active";
    public string? Location { get; set; }
    public string? Region { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? PrimaryMaterial { get; set; }
    public double? EstimatedReserveTons { get; set; }
    public DateTime? OpenedDate { get; set; }
}

public class UpdateExtractionSiteRequest : CreateExtractionSiteRequest
{
    public DateTime? ClosedDate { get; set; }
}
