namespace Mining.Domain.Entities;

/// <summary>
/// Heavy equipment (excavators, haul trucks, drills, etc.) assigned to a site.
/// A safety incident can place equipment into recall, which Logistics listens
/// for in order to prioritize replacement part/unit shipments.
/// </summary>
public class Equipment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid? ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? AssetTag { get; set; }
    public EquipmentType EquipmentType { get; set; } = EquipmentType.HaulTruck;
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Operational;

    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public DateTime? LastInspectionDate { get; set; }
    public DateTime? NextInspectionDueDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum EquipmentType
{
    HaulTruck,
    Excavator,
    Drill,
    Loader,
    Crusher,
    Conveyor,
    Other
}

public enum EquipmentStatus
{
    Operational,
    UnderMaintenance,
    Recalled,
    OutOfService
}
