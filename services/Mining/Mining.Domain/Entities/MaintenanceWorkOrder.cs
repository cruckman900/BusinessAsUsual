namespace Mining.Domain.Entities;

/// <summary>
/// A scheduled or unscheduled maintenance work order against a piece of Equipment.
/// Tracks labor hours, cost, and parts consumed (optionally tied to an Inventory
/// product) so completion can publish a MaintenancePartsConsumedIntegrationEvent
/// for the Inventory module to act on.
/// </summary>
public class MaintenanceWorkOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public MaintenanceWorkOrderType WorkOrderType { get; set; } = MaintenanceWorkOrderType.Scheduled;
    public MaintenanceWorkOrderStatus Status { get; set; } = MaintenanceWorkOrderStatus.Open;

    public DateTime OpenedDate { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedDate { get; set; }

    public double LaborHours { get; set; }
    public decimal Cost { get; set; }
    public string? PerformedBy { get; set; }

    public List<MaintenancePartUsage> PartsUsed { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum MaintenanceWorkOrderType
{
    Scheduled,
    Unscheduled
}

public enum MaintenanceWorkOrderStatus
{
    Open,
    InProgress,
    Completed,
    Cancelled
}
