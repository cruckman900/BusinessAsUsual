namespace Mining.Domain.Entities;

/// <summary>
/// A physical mine/quarry/extraction site operated by the tenant.
/// </summary>
public class ExtractionSite
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Tenant/company identifier for multi-tenant isolation.</summary>
    public Guid CompanyId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public SiteType SiteType { get; set; } = SiteType.OpenPit;
    public SiteStatus Status { get; set; } = SiteStatus.Active;

    public string? Location { get; set; }
    public string? Region { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public string? PrimaryMaterial { get; set; } // e.g. "Iron Ore", "Copper", "Coal"
    public double? EstimatedReserveTons { get; set; }

    public DateTime? OpenedDate { get; set; }
    public DateTime? ClosedDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<MaterialExtraction> Extractions { get; set; } = new List<MaterialExtraction>();
    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
    public ICollection<SafetyIncident> SafetyIncidents { get; set; } = new List<SafetyIncident>();
    public ICollection<EnvironmentalReading> EnvironmentalReadings { get; set; } = new List<EnvironmentalReading>();
    public ICollection<Permit> Permits { get; set; } = new List<Permit>();
    public ICollection<ProductionTarget> ProductionTargets { get; set; } = new List<ProductionTarget>();
    public ICollection<ShiftProductionLog> ShiftProductionLogs { get; set; } = new List<ShiftProductionLog>();
}

public enum SiteType
{
    OpenPit,
    Underground,
    Quarry,
    Placer
}

public enum SiteStatus
{
    Active,
    Suspended,
    UnderMaintenance,
    Closed
}
