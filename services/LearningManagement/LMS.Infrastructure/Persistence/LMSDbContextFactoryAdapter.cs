using LMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LMS.Infrastructure.Persistence;

/// <summary>
/// Adapts a provider-specific <see cref="IDbContextFactory{TContext}"/> (e.g. for
/// <see cref="LMSSqliteDbContext"/> or <see cref="LMSSqlServerDbContext"/>) to the shared
/// <see cref="IDbContextFactory{LMSDbContext}"/> type that provider-agnostic repositories
/// (e.g. MediaAssetRepository) depend on. This avoids having repositories take a generic
/// type parameter or depend on a specific provider, keeping them usable regardless of
/// which provider the host configured via AddLMSInfrastructure.
/// </summary>
/// <typeparam name="TContext">The concrete provider-specific LMSDbContext subclass.</typeparam>
internal sealed class LMSDbContextFactoryAdapter<TContext> : IDbContextFactory<LMSDbContext>
    where TContext : LMSDbContext
{
    private readonly IDbContextFactory<TContext> _innerFactory;

    public LMSDbContextFactoryAdapter(IDbContextFactory<TContext> innerFactory)
    {
        _innerFactory = innerFactory;
    }

    public LMSDbContext CreateDbContext() => _innerFactory.CreateDbContext();

    public async Task<LMSDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => await _innerFactory.CreateDbContextAsync(cancellationToken);
}
