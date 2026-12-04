namespace Mining.Domain.Entities;

/// <summary>
/// A periodic utilization reading for a piece of equipment (engine hours or
/// odometer), used to track usage over time independent of downtime/maintenance.
/// </summary>
public class EquipmentUtilizationReading
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public UtilizationMetricType MetricType { get; set; } = UtilizationMetricType.EngineHours;
    public double Value { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public string? RecordedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum UtilizationMetricType
{
    EngineHours,
    Odometer
}
