using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Platform.Application.DTOs;
using Platform.Application.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Interfaces;

namespace Platform.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPermissionResolutionService _permissionResolutionService;
    private readonly IConfiguration _configuration;

    public AuthService(
        IUserRepository userRepository,
        IPermissionResolutionService permissionResolutionService,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _permissionResolutionService = permissionResolutionService;
        _configuration = configuration;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByUsernameAsync(request.Username);
        if (user == null || !user.IsActive)
        {
            return null;
        }

        if (!PasswordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return null;
        }

        if (user.CompanyId != request.CompanyId)
        {
            return null;
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user);

        return await BuildLoginResponseAsync(user);
    }

    public async Task<LoginResponseDto?> RefreshAsync(RefreshTokenRequestDto request)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId);
        if (user == null || !user.IsActive || user.CompanyId != request.CompanyId)
        {
            return null;
        }

        return await BuildLoginResponseAsync(user);
    }

    public async Task<bool> ChangePasswordAsync(ChangePasswordRequestDto request)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId);
        if (user == null)
        {
            return false;
        }

        if (!PasswordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            return false;
        }

        user.PasswordHash = PasswordHasher.HashPassword(request.NewPassword);
        user.MustChangePassword = false;
        await _userRepository.UpdateAsync(user);

        return true;
    }

    private async Task<LoginResponseDto> BuildLoginResponseAsync(User user)
    {
        var effectivePermissions = await _permissionResolutionService.GetEffectivePermissionsAsync(user.Id);
        var permissionNames = effectivePermissions.Select(p => p.Name).ToList();

        var (token, expiresAt) = IssueToken(user, permissionNames);

        return new LoginResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            MustChangePassword = user.MustChangePassword,
            User = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive,
                EmailConfirmed = user.EmailConfirmed,
                MustChangePassword = user.MustChangePassword,
                EmployeeId = user.EmployeeId,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                LastLoginAt = user.LastLoginAt,
                ProfileImageUrl = user.ProfileImageUrl
            },
            Permissions = permissionNames
        };
    }

    private (string Token, DateTime ExpiresAt) IssueToken(User user, IReadOnlyCollection<string> permissions)
    {
        var jwtSection = _configuration.GetSection("Jwt");
        var issuer = jwtSection["Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is not configured.");
        var audience = jwtSection["Audience"] ?? throw new InvalidOperationException("Jwt:Audience is not configured.");

        // Prefer JWT_SIGNING_KEY from the environment (populated via .env.local/.env.ci or AWS
        // Secrets Manager by ConfigLoader.LoadEnvironmentVariables) so the real signing key is
        // never committed to appsettings.json. Must match the key every other service validates
        // against (see BusinessAsUsual.Infrastructure.Extensions.JwtAuthenticationExtensions).
        var key = Environment.GetEnvironmentVariable("JWT_SIGNING_KEY");
        if (string.IsNullOrWhiteSpace(key))
        {
            key = jwtSection["Key"];
        }
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "JWT signing key is not configured. Set the JWT_SIGNING_KEY environment variable " +
                "(via .env.local/.env.ci or AWS Secrets Manager) or Jwt:Key in configuration.");
        }
        var expiryMinutes = int.TryParse(jwtSection["ExpiryMinutes"], out var minutes) ? minutes : 60;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new("company_id", user.CompanyId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        claims.AddRange(permissions.Select(p => new Claim("permission", p)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
