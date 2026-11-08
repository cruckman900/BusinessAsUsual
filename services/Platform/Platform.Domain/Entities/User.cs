namespace Platform.Domain.Entities;

/// <summary>
/// Represents a user in the Platform system with authentication and authorization details.
/// </summary>
public class User
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; } = false;
    public Guid? EmployeeId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool EmailConfirmed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? ProfileImageUrl { get; set; }

    /// <summary>
    /// Marks a built-in account (e.g. the seeded demo admin user) that must always exist for
    /// the tenant to remain accessible. System users cannot be deleted via the Users admin UI
    /// or <see cref="Platform.Application.Interfaces.IUserService.DeleteUserAsync"/>.
    /// </summary>
    public bool IsSystemUser { get; set; } = false;

    // Navigation properties
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<UserPermission> UserPermissions { get; set; } = new List<UserPermission>();

    // Computed properties
    public string FullName => $"{FirstName} {LastName}".Trim();
}
