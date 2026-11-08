using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

/// <summary>
/// Resolves a user's fully effective permission set by combining every permission granted by
/// their assigned role(s) with their per-user <see cref="Platform.Domain.Entities.UserPermission"/>
/// overrides. A per-user Deny always removes a permission, even if a role grants it; a per-user
/// Grant adds a permission even if no role includes it. This is the single source of truth
/// consumed both by the login flow (to embed permission claims in the issued JWT) and by any
/// in-process authorization checks that need the current effective set.
/// </summary>
public interface IPermissionResolutionService
{
    /// <summary>
    /// Computes the effective permission set for the given user: the union of all permissions
    /// granted by their roles, plus any per-user Grant overrides, minus any per-user Deny
    /// overrides (Deny takes precedence). Expired overrides (<c>ExpiresAt</c> in the past) are
    /// ignored.
    /// </summary>
    Task<IReadOnlyCollection<EffectivePermissionDto>> GetEffectivePermissionsAsync(Guid userId);

    /// <summary>
    /// Convenience check for a single permission name against the user's effective set.
    /// </summary>
    Task<bool> HasPermissionAsync(Guid userId, string permissionName);
}
