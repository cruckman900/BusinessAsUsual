using Platform.Application.DTOs;
using Platform.Application.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Interfaces;

namespace Platform.Application.Services;

/// <inheritdoc cref="IPermissionResolutionService"/>
public class PermissionResolutionService : IPermissionResolutionService
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUserPermissionRepository _userPermissionRepository;

    public PermissionResolutionService(
        IRoleRepository roleRepository,
        IUserPermissionRepository userPermissionRepository)
    {
        _roleRepository = roleRepository;
        _userPermissionRepository = userPermissionRepository;
    }

    public async Task<IReadOnlyCollection<EffectivePermissionDto>> GetEffectivePermissionsAsync(Guid userId)
    {
        var roles = await _roleRepository.GetRolesByUserAsync(userId);

        // Start with the union of every permission granted by any of the user's roles.
        var effective = new Dictionary<string, Permission>();
        foreach (var role in roles)
        {
            foreach (var rolePermission in role.RolePermissions)
            {
                effective[rolePermission.Permission.Name] = rolePermission.Permission;
            }
        }

        // Layer per-user overrides on top. Grants add permissions the roles didn't include;
        // Deny always wins, even over a role-granted permission - evaluated last so it cannot
        // be re-added by a role processed afterward.
        var overrides = await _userPermissionRepository.GetByUserIdAsync(userId);
        var now = DateTime.UtcNow;

        foreach (var over in overrides)
        {
            if (over.ExpiresAt is not null && over.ExpiresAt <= now)
            {
                continue; // expired override - ignore
            }

            if (over.Effect == PermissionEffect.Grant)
            {
                effective[over.Permission.Name] = over.Permission;
            }
        }

        foreach (var over in overrides)
        {
            if (over.ExpiresAt is not null && over.ExpiresAt <= now)
            {
                continue;
            }

            if (over.Effect == PermissionEffect.Deny)
            {
                effective.Remove(over.Permission.Name);
            }
        }

        return effective.Values
            .Select(p => new EffectivePermissionDto
            {
                Name = p.Name,
                Module = p.Module,
                Resource = p.Resource,
                Action = p.Action
            })
            .ToList();
    }

    public async Task<bool> HasPermissionAsync(Guid userId, string permissionName)
    {
        var effective = await GetEffectivePermissionsAsync(userId);
        return effective.Any(p => string.Equals(p.Name, permissionName, StringComparison.OrdinalIgnoreCase));
    }
}
