namespace Mining.Application.DTOs;

public class EquipmentUtilizationReadingDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public string MetricType { get; set; } = string.Empty;
    public double Value { get; set; }
    public DateTime RecordedAtUtc { get; set; }
    public string? RecordedBy { get; set; }
}

public class CreateEquipmentUtilizationReadingRequest
{
    public Guid EquipmentId { get; set; }
    public string MetricType { get; set; } = "EngineHours";
    public double Value { get; set; }
    public DateTime? RecordedAtUtc { get; set; }
    public string? RecordedBy { get; set; }
}
