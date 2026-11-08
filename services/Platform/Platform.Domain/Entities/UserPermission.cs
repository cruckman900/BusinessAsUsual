namespace Platform.Domain.Entities;

/// <summary>
/// Per-user permission override, layered on top of a user's role-derived permissions.
/// Allows granting a permission to a specific user that none of their roles include
/// (e.g. a one-off approval delegation), or explicitly denying a permission that would
/// otherwise be inherited from a role (e.g. a user who has the "Manager" role but should
/// not be able to approve payroll). Deny always wins over any Grant when computing a
/// user's effective permission set - see PermissionResolutionService.
/// </summary>
public class UserPermission
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;

    public PermissionEffect Effect { get; set; } = PermissionEffect.Grant;

    /// <summary>
    /// Optional reason/justification for the override, shown in audit/admin UI.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Optional expiration for time-bound overrides (e.g. a temporary delegation).
    /// Null means the override does not expire on its own.
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public Guid? AssignedBy { get; set; } // UserId of admin who created this override
}
