namespace Mining.Application.DTOs;

public class EquipmentDto
{
    public Guid Id { get; set; }
    public Guid? ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AssetTag { get; set; }
    public string EquipmentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public DateTime? LastInspectionDate { get; set; }
    public DateTime? NextInspectionDueDate { get; set; }
}

public class CreateEquipmentRequest
{
    public Guid? ExtractionSiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AssetTag { get; set; }
    public string EquipmentType { get; set; } = "HaulTruck";
    public string Status { get; set; } = "Operational";
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public DateTime? LastInspectionDate { get; set; }
    public DateTime? NextInspectionDueDate { get; set; }
}

public class UpdateEquipmentRequest : CreateEquipmentRequest
{
}
