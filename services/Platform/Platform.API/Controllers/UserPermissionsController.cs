using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.DTOs;
using Platform.Application.Interfaces;

namespace Platform.API.Controllers;

/// <summary>
/// Manages per-user permission overrides (Grant/Deny) that layer on top of a user's
/// role-derived permissions. See <see cref="Platform.Domain.Entities.UserPermission"/> and
/// <see cref="IPermissionResolutionService"/> for how overrides combine with role grants.
/// </summary>
[ApiController]
[Route("api/users/{userId:guid}/permissions")]
[Authorize(Policy = "Permission:Platform.Permissions.Assign")]
public class UserPermissionsController : ControllerBase
{
    private readonly IUserPermissionService _userPermissionService;
    private readonly IPermissionResolutionService _permissionResolutionService;
    private readonly ILogger<UserPermissionsController> _logger;

    public UserPermissionsController(
        IUserPermissionService userPermissionService,
        IPermissionResolutionService permissionResolutionService,
        ILogger<UserPermissionsController> logger)
    {
        _userPermissionService = userPermissionService;
        _permissionResolutionService = permissionResolutionService;
        _logger = logger;
    }

    /// <summary>
    /// Gets the raw per-user overrides (Grant/Deny) configured for this user, not including
    /// permissions inherited from roles. Use <see cref="GetEffective"/> for the fully resolved set.
    /// </summary>
    [HttpGet("overrides")]
    public async Task<ActionResult<IEnumerable<UserPermissionDto>>> GetOverrides(Guid userId)
    {
        try
        {
            var overrides = await _userPermissionService.GetOverridesForUserAsync(userId);
            return Ok(overrides);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permission overrides for user {UserId}", userId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Gets the user's fully effective permission set: every permission granted by their
    /// role(s), plus any per-user Grant overrides, minus any per-user Deny overrides.
    /// </summary>
    [HttpGet("effective")]
    public async Task<ActionResult<IReadOnlyCollection<EffectivePermissionDto>>> GetEffective(Guid userId)
    {
        try
        {
            var effective = await _permissionResolutionService.GetEffectivePermissionsAsync(userId);
            return Ok(effective);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolving effective permissions for user {UserId}", userId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Creates or updates a Grant/Deny override for the given user/permission pair.
    /// </summary>
    [HttpPut("overrides/{permissionId:guid}")]
    public async Task<ActionResult<UserPermissionDto>> SetOverride(
        Guid userId,
        Guid permissionId,
        [FromBody] CreateUserPermissionOverrideDto dto)
    {
        try
        {
            dto.UserId = userId;
            dto.PermissionId = permissionId;
            var result = await _userPermissionService.SetOverrideAsync(dto);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting permission override for user {UserId}, permission {PermissionId}", userId, permissionId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Removes an override so the permission for this user falls back to whatever their
    /// role(s) grant.
    /// </summary>
    [HttpDelete("overrides/{permissionId:guid}")]
    public async Task<ActionResult> RemoveOverride(Guid userId, Guid permissionId)
    {
        try
        {
            await _userPermissionService.RemoveOverrideAsync(userId, permissionId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing permission override for user {UserId}, permission {PermissionId}", userId, permissionId);
            return StatusCode(500, "Internal server error");
        }
    }
}
