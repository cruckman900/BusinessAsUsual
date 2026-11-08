namespace Platform.Application.DTOs;

/// <summary>
/// A single permission name in a user's fully-resolved effective permission set (role grants
/// plus per-user overrides, with Deny always winning). This is the shape embedded as JWT claims
/// at login and consumed by policy-based authorization on the API side.
/// </summary>
public class EffectivePermissionDto
{
    public string Name { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
}
