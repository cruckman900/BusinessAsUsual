using Platform.Application.DTOs;
using Platform.Application.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Interfaces;

namespace Platform.Application.Services;

public class UserPermissionService : IUserPermissionService
{
    private readonly IUserPermissionRepository _userPermissionRepository;
    private readonly IPermissionRepository _permissionRepository;

    public UserPermissionService(
        IUserPermissionRepository userPermissionRepository,
        IPermissionRepository permissionRepository)
    {
        _userPermissionRepository = userPermissionRepository;
        _permissionRepository = permissionRepository;
    }

    public async Task<IEnumerable<UserPermissionDto>> GetOverridesForUserAsync(Guid userId)
    {
        var overrides = await _userPermissionRepository.GetByUserIdAsync(userId);
        return overrides.Select(MapToDto);
    }

    public async Task<UserPermissionDto> SetOverrideAsync(CreateUserPermissionOverrideDto dto)
    {
        if (!Enum.TryParse<PermissionEffect>(dto.Effect, ignoreCase: true, out var effect))
        {
            throw new ArgumentException($"Invalid permission effect '{dto.Effect}'. Expected 'Grant' or 'Deny'.");
        }

        var permission = await _permissionRepository.GetByIdAsync(dto.PermissionId)
            ?? throw new InvalidOperationException($"Permission '{dto.PermissionId}' was not found.");

        var existing = await _userPermissionRepository.GetAsync(dto.UserId, dto.PermissionId);
        if (existing is not null)
        {
            existing.Effect = effect;
            existing.Reason = dto.Reason;
            existing.ExpiresAt = dto.ExpiresAt;
            existing.AssignedBy = dto.AssignedBy;
            existing.AssignedAt = DateTime.UtcNow;
            var updated = await _userPermissionRepository.UpdateAsync(existing);
            updated.Permission = permission;
            return MapToDto(updated);
        }

        var created = new UserPermission
        {
            Id = Guid.NewGuid(),
            UserId = dto.UserId,
            PermissionId = dto.PermissionId,
            Effect = effect,
            Reason = dto.Reason,
            ExpiresAt = dto.ExpiresAt,
            AssignedBy = dto.AssignedBy,
            AssignedAt = DateTime.UtcNow
        };

        var addedResult = await _userPermissionRepository.AddAsync(created);
        addedResult.Permission = permission;
        return MapToDto(addedResult);
    }

    public Task RemoveOverrideAsync(Guid userId, Guid permissionId)
    {
        return _userPermissionRepository.DeleteAsync(userId, permissionId);
    }

    private static UserPermissionDto MapToDto(UserPermission up) => new()
    {
        Id = up.Id,
        UserId = up.UserId,
        PermissionId = up.PermissionId,
        PermissionName = up.Permission?.Name ?? string.Empty,
        Effect = up.Effect.ToString(),
        Reason = up.Reason,
        ExpiresAt = up.ExpiresAt,
        AssignedAt = up.AssignedAt,
        AssignedBy = up.AssignedBy
    };
}
