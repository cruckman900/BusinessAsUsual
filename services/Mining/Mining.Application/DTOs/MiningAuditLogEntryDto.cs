namespace Mining.Application.DTOs;

public class MiningAuditLogEntryDto
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? PerformedBy { get; set; }
    public DateTime PerformedAtUtc { get; set; }
}
