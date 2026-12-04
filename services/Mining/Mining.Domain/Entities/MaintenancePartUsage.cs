namespace Mining.Domain.Entities;

/// <summary>
/// A part consumed by a maintenance work order. ProductId optionally links to an
/// Inventory.Domain.Entities.Product (cross-module reference by Guid only, no
/// hard FK, since Mining and Inventory are separate bounded contexts/databases).
/// </summary>
public class MaintenancePartUsage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MaintenanceWorkOrderId { get; set; }
    public MaintenanceWorkOrder? MaintenanceWorkOrder { get; set; }

    public Guid? ProductId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public int QuantityUsed { get; set; }
    public decimal? UnitCost { get; set; }
}
