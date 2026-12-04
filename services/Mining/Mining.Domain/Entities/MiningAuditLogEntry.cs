namespace Mining.Domain.Entities;

/// <summary>
/// A lightweight audit trail entry recording a user-driven change to a Mining entity
/// (status changes, creates, deletes, etc.). Written by application services alongside
/// their normal repository calls so compliance audits can answer "who changed what, when."
/// </summary>
public class MiningAuditLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    /// <summary>The entity type that changed, e.g. "ExtractionSite", "Equipment", "SafetyIncident".</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>The Id of the entity that changed.</summary>
    public Guid EntityId { get; set; }

    /// <summary>Short description of the action, e.g. "StatusChanged", "Created", "Deleted".</summary>
    public string Action { get; set; } = string.Empty;

    public string? OldValue { get; set; }
    public string? NewValue { get; set; }

    /// <summary>Display name/username of the user who made the change, if known.</summary>
    public string? PerformedBy { get; set; }

    public DateTime PerformedAtUtc { get; set; } = DateTime.UtcNow;
}
