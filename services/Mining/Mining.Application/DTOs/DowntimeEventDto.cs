namespace Mining.Application.DTOs;

public class DowntimeEventDto
{
    public Guid Id { get; set; }
    public Guid EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public double? DurationHours { get; set; }
}

public class CreateDowntimeEventRequest
{
    public Guid EquipmentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime? StartedAtUtc { get; set; }
}

public class ResolveDowntimeEventRequest
{
    public DateTime? EndedAtUtc { get; set; }
}

/// <summary>
/// Aggregate reliability metrics for a single piece of equipment: MTBF (mean
/// time between failures, in hours) and MTTR (mean time to repair, in hours),
/// computed from its DowntimeEvent history.
/// </summary>
public class EquipmentReliabilityMetricsDto
{
    public Guid EquipmentId { get; set; }
    public string? EquipmentName { get; set; }
    public int FailureCount { get; set; }
    public double? MeanTimeBetweenFailuresHours { get; set; }
    public double? MeanTimeToRepairHours { get; set; }
}
