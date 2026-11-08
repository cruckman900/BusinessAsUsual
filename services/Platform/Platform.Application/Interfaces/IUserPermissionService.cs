using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

/// <summary>
/// Manages per-user permission overrides (Grant/Deny), which layer on top of a user's
/// role-derived permissions. See <see cref="Platform.Domain.Entities.UserPermission"/> and
/// <see cref="IPermissionResolutionService"/> for how overrides combine with role grants.
/// </summary>
public interface IUserPermissionService
{
    Task<IEnumerable<UserPermissionDto>> GetOverridesForUserAsync(Guid userId);
    Task<UserPermissionDto> SetOverrideAsync(CreateUserPermissionOverrideDto dto);
    Task RemoveOverrideAsync(Guid userId, Guid permissionId);
}
