namespace Mining.Application.DTOs;

public class InspectionRecordDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public string InspectorName { get; set; } = string.Empty;
    public DateTime InspectionDate { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? ChecklistSummary { get; set; }
    public string? Notes { get; set; }
    public DateTime? NextInspectionDueDate { get; set; }
}

public class CreateInspectionRecordRequest
{
    public Guid EquipmentId { get; set; }
    public string InspectorName { get; set; } = string.Empty;
    public DateTime InspectionDate { get; set; } = DateTime.UtcNow;
    public string Result { get; set; } = "Pass";
    public string? ChecklistSummary { get; set; }
    public string? Notes { get; set; }
    public DateTime? NextInspectionDueDate { get; set; }
}
