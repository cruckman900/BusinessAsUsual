namespace Mining.Domain.Entities;

/// <summary>
/// A downtime event for a piece of equipment, used to compute MTBF (mean time
/// between failures) and MTTR (mean time to repair) metrics. Optionally linked
/// to the MaintenanceWorkOrder that resolved it.
/// </summary>
public class DowntimeEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public Guid? MaintenanceWorkOrderId { get; set; }

    public string Reason { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAtUtc { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
