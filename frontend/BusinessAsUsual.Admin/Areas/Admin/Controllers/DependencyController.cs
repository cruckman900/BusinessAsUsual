using BusinessAsUsual.Admin.Attributes;
using BusinessAsUsual.Admin.Dtos;
using BusinessAsUsual.Admin.Services;
using Microsoft.AspNetCore.Mvc;

namespace BusinessAsUsual.Admin.Areas.Admin.Controllers
{
    /// <summary>
    /// Provides the Admin dependency and vulnerability intelligence dashboard, surfacing open
    /// Dependabot alerts and the full SBOM-based dependency inventory across the
    /// BusinessAsUsual, BusinessAsUsual-Android, and BusinessAsUsual-iOS GitHub repositories.
    /// </summary>
    /// <remarks>Data is served from an in-memory cache (<see cref="IDependencyScanCache"/>)
    /// populated by a background refresh service. This controller reads that cache and offers a
    /// manual "Rescan Now" endpoint to force an immediate refresh ahead of the next scheduled run.</remarks>
    [Area("Admin")]
    [AdminAuth]
    public class DependencyController : Controller
    {
        private readonly IDependencyScanCache _cache;
        private readonly DependencyScanRefreshService _refreshService;

        /// <summary>
        /// Initializes a new instance of the <see cref="DependencyController"/> class.
        /// </summary>
        /// <param name="cache">Cache holding the most recent dependency scan result.</param>
        /// <param name="refreshService">Hosted service used to trigger an on-demand rescan.</param>
        public DependencyController(IDependencyScanCache cache, DependencyScanRefreshService refreshService)
        {
            _cache = cache;
            _refreshService = refreshService;
        }

        /// <summary>
        /// Renders the main dependency/vulnerability dashboard page.
        /// </summary>
        public IActionResult Index()
        {
            var model = new DependencyDashboardViewModel
            {
                Vulnerabilities = _cache.Current ?? new DependencyScanResultDto(),
                Inventory = _cache.CurrentInventory ?? new DependencyInventoryResultDto()
            };
            return View(model);
        }

        /// <summary>
        /// Returns the current scan result as JSON, used by the page to refresh without a full
        /// reload (e.g. after a manual rescan completes).
        /// </summary>
        [HttpGet]
        [Route("/api/dependency/scan-result")]
        public IActionResult GetScanResult()
        {
            var model = _cache.Current ?? new DependencyScanResultDto();
            return Ok(model);
        }

        /// <summary>
        /// Returns the current dependency inventory (SBOM-derived) as JSON.
        /// </summary>
        [HttpGet]
        [Route("/api/dependency/inventory")]
        public IActionResult GetInventory()
        {
            var model = _cache.CurrentInventory ?? new DependencyInventoryResultDto();
            return Ok(model);
        }

        /// <summary>
        /// Forces an immediate rescan of all configured GitHub repositories and returns the
        /// refreshed result. Intended for the dashboard's "Rescan Now" button.
        /// </summary>
        [HttpPost]
        [Route("/api/dependency/rescan")]
        public async Task<IActionResult> RescanNow(CancellationToken cancellationToken)
        {
            await _refreshService.RefreshAsync(cancellationToken);
            var model = new DependencyDashboardViewModel
            {
                Vulnerabilities = _cache.Current ?? new DependencyScanResultDto(),
                Inventory = _cache.CurrentInventory ?? new DependencyInventoryResultDto()
            };
            return Ok(model);
        }
    }
}
