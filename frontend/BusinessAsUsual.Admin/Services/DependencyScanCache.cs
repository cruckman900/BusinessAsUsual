using BusinessAsUsual.Admin.Dtos;

namespace BusinessAsUsual.Admin.Services
{
    /// <summary>
    /// Thread-safe in-memory holder for the most recent dependency/vulnerability scan result.
    /// Read by the Admin controller/views; written by <see cref="DependencyScanRefreshService"/>
    /// and by on-demand "Rescan Now" requests.
    /// </summary>
    public interface IDependencyScanCache
    {
        /// <summary>The most recent vulnerability scan result, or null if a scan has not completed yet.</summary>
        DependencyScanResultDto? Current { get; }

        /// <summary>The most recent full dependency inventory (SBOM-based), or null if not yet fetched.</summary>
        DependencyInventoryResultDto? CurrentInventory { get; }

        /// <summary>Replaces the cached vulnerability scan result.</summary>
        void Set(DependencyScanResultDto result);

        /// <summary>Replaces the cached dependency inventory.</summary>
        void SetInventory(DependencyInventoryResultDto result);
    }

    /// <inheritdoc />
    public class DependencyScanCache : IDependencyScanCache
    {
        private readonly object _lock = new();
        private DependencyScanResultDto? _current;
        private DependencyInventoryResultDto? _currentInventory;

        /// <inheritdoc />
        public DependencyScanResultDto? Current
        {
            get
            {
                lock (_lock)
                {
                    return _current;
                }
            }
        }

        /// <inheritdoc />
        public DependencyInventoryResultDto? CurrentInventory
        {
            get
            {
                lock (_lock)
                {
                    return _currentInventory;
                }
            }
        }

        /// <inheritdoc />
        public void Set(DependencyScanResultDto result)
        {
            lock (_lock)
            {
                _current = result;
            }
        }

        /// <inheritdoc />
        public void SetInventory(DependencyInventoryResultDto result)
        {
            lock (_lock)
            {
                _currentInventory = result;
            }
        }
    }
}
