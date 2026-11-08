using Microsoft.EntityFrameworkCore;
using Platform.Domain.Entities;
using Platform.Domain.Interfaces;
using Platform.Infrastructure.Data;

namespace Platform.Infrastructure.Repositories;

public class UserPermissionRepository : IUserPermissionRepository
{
    private readonly PlatformDbContext _context;

    public UserPermissionRepository(PlatformDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<UserPermission>> GetByUserIdAsync(Guid userId)
    {
        return await _context.UserPermissions
            .Include(up => up.Permission)
            .Where(up => up.UserId == userId)
            .ToListAsync();
    }

    public async Task<UserPermission?> GetAsync(Guid userId, Guid permissionId)
    {
        return await _context.UserPermissions
            .FirstOrDefaultAsync(up => up.UserId == userId && up.PermissionId == permissionId);
    }

    public async Task<UserPermission> AddAsync(UserPermission userPermission)
    {
        _context.UserPermissions.Add(userPermission);
        await _context.SaveChangesAsync();
        return userPermission;
    }

    public async Task<UserPermission> UpdateAsync(UserPermission userPermission)
    {
        _context.UserPermissions.Update(userPermission);
        await _context.SaveChangesAsync();
        return userPermission;
    }

    public async Task DeleteAsync(Guid userId, Guid permissionId)
    {
        var existing = await GetAsync(userId, permissionId);
        if (existing is not null)
        {
            _context.UserPermissions.Remove(existing);
            await _context.SaveChangesAsync();
        }
    }
}
