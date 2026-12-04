namespace Mining.Application.DTOs;

public class MaintenanceWorkOrderDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string WorkOrderType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime OpenedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public double LaborHours { get; set; }
    public decimal Cost { get; set; }
    public string? PerformedBy { get; set; }
    public List<MaintenancePartUsageDto> PartsUsed { get; set; } = new();
}

public class MaintenancePartUsageDto
{
    public Guid Id { get; set; }
    public Guid? ProductId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public int QuantityUsed { get; set; }
    public decimal? UnitCost { get; set; }
}

public class CreateMaintenancePartUsageRequest
{
    public Guid? ProductId { get; set; }
    public string PartName { get; set; } = string.Empty;
    public int QuantityUsed { get; set; }
    public decimal? UnitCost { get; set; }
}

public class CreateMaintenanceWorkOrderRequest
{
    public Guid EquipmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string WorkOrderType { get; set; } = "Scheduled";
    public double LaborHours { get; set; }
    public decimal Cost { get; set; }
    public string? PerformedBy { get; set; }
    public List<CreateMaintenancePartUsageRequest> PartsUsed { get; set; } = new();
}

public class UpdateMaintenanceWorkOrderStatusRequest
{
    public string Status { get; set; } = "Open";
}
