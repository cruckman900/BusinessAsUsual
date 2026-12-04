using BusinessAsUsual.Application.Services;
using LMS.Domain.Entities;
using LMS.Domain.Repositories;
using LMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Repositories;

public class MediaAssetRepository : IMediaAssetRepository
{
    private readonly IDbContextFactory<LMSDbContext> _contextFactory;
    private readonly ITenantContext? _tenantContext;

    // ITenantContext is resolved here (MediaAssetRepository is scoped, so this correctly
    // comes from the current request/circuit scope), then applied to each context created by
    // the factory below. The factory itself is a singleton and cannot resolve scoped services
    // like ITenantContext from the root provider, so it must be supplied this way rather than
    // through LMSDbContext's constructor.
    public MediaAssetRepository(IDbContextFactory<LMSDbContext> contextFactory, ITenantContext? tenantContext = null)
    {
        _contextFactory = contextFactory;
        _tenantContext = tenantContext;
    }

    private async Task<LMSDbContext> CreateContextAsync(CancellationToken cancellationToken)
    {
        var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        context.TenantContext = _tenantContext;
        return context;
    }

    public async Task<MediaAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var context = await CreateContextAsync(cancellationToken);
        return await context.MediaAssets
            .Include(m => m.Course)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<MediaAsset>> GetByCourseIdAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        await using var context = await CreateContextAsync(cancellationToken);
        return await context.MediaAssets
            .Where(m => m.CourseId == courseId)
            .OrderByDescending(m => m.UploadedDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MediaAsset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await CreateContextAsync(cancellationToken);
        return await context.MediaAssets
            .Include(m => m.Course)
            .OrderByDescending(m => m.UploadedDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<MediaAsset> AddAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default)
    {
        await using var context = await CreateContextAsync(cancellationToken);
        context.MediaAssets.Add(mediaAsset);
        await context.SaveChangesAsync(cancellationToken);
        return mediaAsset;
    }

    public async Task UpdateAsync(MediaAsset mediaAsset, CancellationToken cancellationToken = default)
    {
        await using var context = await CreateContextAsync(cancellationToken);
        context.MediaAssets.Update(mediaAsset);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var context = await CreateContextAsync(cancellationToken);
        var mediaAsset = await context.MediaAssets.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (mediaAsset != null)
        {
            context.MediaAssets.Remove(mediaAsset);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
