using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

/// <summary>
/// Handles the internal Platform-issued authentication flow: verifying credentials, issuing
/// signed JWTs with embedded effective-permission claims, refreshing a token's claims without
/// requiring the user to re-enter credentials, and changing a password (clearing the
/// <see cref="Platform.Domain.Entities.User.MustChangePassword"/> flag once satisfied).
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Verifies the given username/password against the stored hash for a user scoped to the
    /// given company. Returns <c>null</c> if the credentials are invalid or the user is
    /// inactive; otherwise returns a signed JWT plus the user's effective permission claims.
    /// </summary>
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);

    /// <summary>
    /// Re-issues a fresh JWT for an already-known user/company pair, recomputing effective
    /// permission claims. Does not re-verify a password; callers must already have validated
    /// the caller's identity (e.g. via the currently valid token/cookie) before invoking this.
    /// </summary>
    Task<LoginResponseDto?> RefreshAsync(RefreshTokenRequestDto request);

    /// <summary>
    /// Verifies the current password, then updates the user's stored hash to the new password
    /// and clears <see cref="Platform.Domain.Entities.User.MustChangePassword"/>. Returns
    /// <c>false</c> if the current password does not match or the user cannot be found.
    /// </summary>
    Task<bool> ChangePasswordAsync(ChangePasswordRequestDto request);
}
