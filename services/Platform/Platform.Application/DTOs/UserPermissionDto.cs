namespace Platform.Application.DTOs;

/// <summary>
/// A per-user permission override (Grant or Deny), as exposed to/from the admin API and UI.
/// </summary>
public class UserPermissionDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }
    public string PermissionName { get; set; } = string.Empty;
    public string Effect { get; set; } = "Grant"; // "Grant" | "Deny"
    public string? Reason { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime AssignedAt { get; set; }
    public Guid? AssignedBy { get; set; }
}

public class CreateUserPermissionOverrideDto
{
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }
    public string Effect { get; set; } = "Grant"; // "Grant" | "Deny"
    public string? Reason { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public Guid? AssignedBy { get; set; }
}
