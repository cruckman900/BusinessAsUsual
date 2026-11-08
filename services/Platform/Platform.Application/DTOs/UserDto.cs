namespace Platform.Application.DTOs;

public class UserDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool MustChangePassword { get; set; }
    public Guid? EmployeeId { get; set; }
    public bool IsSystemUser { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? ProfileImageUrl { get; set; }
    public List<RoleDto> Roles { get; set; } = new();
}

public class CreateUserDto
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public Guid? EmployeeId { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}

/// <summary>
/// Result of creating a user, including the generated one-time password shown to the admin
/// exactly once. The password itself is never persisted or retrievable again after this call.
/// </summary>
public class CreateUserResultDto
{
    public UserDto User { get; set; } = new();
    public string OneTimePassword { get; set; } = string.Empty;
}

public class UpdateUserDto
{
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}

/// <summary>
/// Result of an admin-triggered password reset: a freshly generated one-time password,
/// shown once, with <c>MustChangePassword</c> re-armed on the user.
/// </summary>
public class ResetPasswordResultDto
{
    public string OneTimePassword { get; set; } = string.Empty;
}

