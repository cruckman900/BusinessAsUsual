namespace BusinessAsUsual.Core.Events.Integration;

/// <summary>
/// Raised by Mining when a maintenance work order is completed and consumed one
/// or more tracked parts. Inventory listens for this to decrement stock for any
/// part usage lines that reference a known Inventory ProductId.
/// </summary>
public sealed class MaintenancePartsConsumedIntegrationEvent : IntegrationEvent
{
    public override string EventType => "mining.maintenance.parts-consumed";

    public Guid CompanyId { get; init; }
    public Guid WorkOrderId { get; init; }
    public Guid EquipmentId { get; init; }
    public string EquipmentName { get; init; } = string.Empty;

    public List<MaintenancePartConsumedLine> Parts { get; init; } = new();

    public DateTime CompletedAtUtc { get; init; }
}

public sealed class MaintenancePartConsumedLine
{
    public Guid? ProductId { get; init; }
    public string PartName { get; init; } = string.Empty;
    public int QuantityUsed { get; init; }
}
