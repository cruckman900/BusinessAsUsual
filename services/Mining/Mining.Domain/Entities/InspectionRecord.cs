namespace Mining.Domain.Entities;

/// <summary>
/// A single equipment inspection event, superseding the simple
/// Equipment.LastInspectionDate/NextInspectionDueDate fields with full history
/// (inspector, checklist outcome, notes).
/// </summary>
public class InspectionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }

    public string InspectorName { get; set; } = string.Empty;
    public DateTime InspectionDate { get; set; } = DateTime.UtcNow;
    public InspectionResult Result { get; set; } = InspectionResult.Pass;
    public string? ChecklistSummary { get; set; }
    public string? Notes { get; set; }
    public DateTime? NextInspectionDueDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum InspectionResult
{
    Pass,
    PassWithNotes,
    Fail
}
