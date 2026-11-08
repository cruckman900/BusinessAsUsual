using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.DTOs;
using Platform.Application.Interfaces;

namespace Platform.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Verifies credentials for a company-scoped user and, on success, issues a signed JWT with
    /// the user's effective permission claims embedded.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto request)
    {
        try
        {
            var result = await _authService.LoginAsync(request);
            if (result == null)
            {
                return Unauthorized("Invalid username or password.");
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for user {Username}", request.Username);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Re-issues a fresh JWT for an already-authenticated user, recomputing effective permission
    /// claims. Requires the caller to already hold a valid token for the requested user.
    /// </summary>
    [HttpPost("refresh")]
    [Authorize]
    public async Task<ActionResult<LoginResponseDto>> Refresh(RefreshTokenRequestDto request)
    {
        try
        {
            var result = await _authService.RefreshAsync(request);
            if (result == null)
            {
                return Unauthorized("User is inactive or not found.");
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing token for user {UserId}", request.UserId);
            return StatusCode(500, "Internal server error");
        }
    }

    /// <summary>
    /// Changes the current user's password, clearing the must-change-password flag once
    /// satisfied. Requires the caller to already hold a valid token.
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult> ChangePassword(ChangePasswordRequestDto request)
    {
        try
        {
            var success = await _authService.ChangePasswordAsync(request);
            if (!success)
            {
                return BadRequest("Current password is incorrect or user was not found.");
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for user {UserId}", request.UserId);
            return StatusCode(500, "Internal server error");
        }
    }
}
