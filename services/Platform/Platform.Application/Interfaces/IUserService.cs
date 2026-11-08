using Platform.Application.DTOs;

namespace Platform.Application.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserDto>> GetAllUsersAsync();
    Task<UserDto?> GetUserByIdAsync(Guid id);
    Task<UserDto?> GetUserByUsernameAsync(string username);
    Task<CreateUserResultDto> CreateUserAsync(CreateUserDto createUserDto);
    Task<UserDto> UpdateUserAsync(Guid id, UpdateUserDto updateUserDto);
    Task DeleteUserAsync(Guid id);
    Task<IEnumerable<UserDto>> GetUsersByRoleAsync(Guid roleId);

    /// <summary>
    /// Generates a fresh one-time password for the given user, stores its hash, and re-arms
    /// <see cref="Platform.Domain.Entities.User.MustChangePassword"/>. The plaintext password is
    /// returned exactly once and never persisted.
    /// </summary>
    Task<ResetPasswordResultDto> ResetPasswordAsync(Guid userId);
}
