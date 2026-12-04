namespace BusinessAsUsual.Admin.Services
{
    /// <summary>
    /// Background service that periodically refreshes the dependency/vulnerability scan cache
    /// by calling <see cref="IGitHubSecurityService"/>. Runs once at startup and then on a fixed
    /// interval so the Admin dashboard always has reasonably fresh data without every page view
    /// hitting the GitHub API (which is rate-limited).
    /// </summary>
    public class DependencyScanRefreshService : BackgroundService
    {
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(6);

        private readonly IGitHubSecurityService _gitHubSecurityService;
        private readonly IDependencyScanCache _cache;
        private readonly ILogger<DependencyScanRefreshService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DependencyScanRefreshService"/> class.
        /// </summary>
        /// <param name="gitHubSecurityService">Service used to query GitHub for Dependabot alerts.</param>
        /// <param name="cache">Cache updated with each successful scan.</param>
        /// <param name="logger">Logger used to record scan failures.</param>
        public DependencyScanRefreshService(
            IGitHubSecurityService gitHubSecurityService,
            IDependencyScanCache cache,
            ILogger<DependencyScanRefreshService> logger)
        {
            _gitHubSecurityService = gitHubSecurityService;
            _cache = cache;
            _logger = logger;
        }

        /// <inheritdoc />
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await RefreshAsync(stoppingToken);

                try
                {
                    await Task.Delay(RefreshInterval, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    // Expected during shutdown.
                }
            }
        }

        /// <summary>
        /// Runs a scan immediately and updates the cache. Exposed so the "Rescan Now" controller
        /// action can force a refresh outside the normal interval.
        /// </summary>
        public async Task RefreshAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _gitHubSecurityService.ScanAllRepositoriesAsync(cancellationToken);
                _cache.Set(result);
                _logger.LogInformation(
                    "Dependency scan completed: {TotalAlerts} open alerts across {RepoCount} repositories",
                    result.TotalOpenAlerts,
                    result.Repositories.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dependency scan refresh failed");
            }

            try
            {
                var inventory = await _gitHubSecurityService.GetDependencyInventoryAsync(cancellationToken);
                _cache.SetInventory(inventory);
                _logger.LogInformation(
                    "Dependency inventory refreshed: {TotalPackages} packages across {RepoCount} repositories",
                    inventory.TotalPackages,
                    inventory.Repositories.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Dependency inventory refresh failed");
            }
        }
    }
}
