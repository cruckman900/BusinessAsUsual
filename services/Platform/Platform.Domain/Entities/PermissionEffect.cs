namespace Platform.Domain.Entities;

/// <summary>
/// Whether a per-user permission override grants or explicitly revokes a permission
/// that would otherwise be inherited from the user's role(s).
/// </summary>
public enum PermissionEffect
{
    /// <summary>
    /// Grants the permission to the user even if none of their roles include it.
    /// </summary>
    Grant = 0,

    /// <summary>
    /// Revokes the permission for the user even if one of their roles includes it.
    /// Deny always takes precedence over any Grant (role-based or per-user).
    /// </summary>
    Deny = 1
}
