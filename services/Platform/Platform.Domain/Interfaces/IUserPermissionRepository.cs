using Platform.Domain.Entities;

namespace Platform.Domain.Interfaces;

/// <summary>
/// Repository for per-user permission overrides (<see cref="UserPermission"/>), layered on
/// top of role-derived permissions. See <see cref="UserPermission"/> and
/// <c>IPermissionResolutionService</c> for how overrides combine with role grants.
/// </summary>
public interface IUserPermissionRepository
{
    Task<IEnumerable<UserPermission>> GetByUserIdAsync(Guid userId);
    Task<UserPermission?> GetAsync(Guid userId, Guid permissionId);
    Task<UserPermission> AddAsync(UserPermission userPermission);
    Task<UserPermission> UpdateAsync(UserPermission userPermission);
    Task DeleteAsync(Guid userId, Guid permissionId);
}
