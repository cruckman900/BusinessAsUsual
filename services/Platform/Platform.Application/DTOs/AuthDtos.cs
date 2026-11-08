namespace Platform.Application.DTOs;

public class LoginRequestDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public Guid CompanyId { get; set; }
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool MustChangePassword { get; set; }
    public UserDto User { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
}

/// <summary>
/// Re-issues a fresh token for an already-authenticated user, recomputing effective permission
/// claims. Used by the "Refresh My Permissions" action so a user doesn't have to fully log out
/// and back in after a role/permission change.
/// </summary>
public class RefreshTokenRequestDto
{
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; }
}

public class ChangePasswordRequestDto
{
    public Guid UserId { get; set; }
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
