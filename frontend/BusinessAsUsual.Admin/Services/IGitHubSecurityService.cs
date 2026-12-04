using BusinessAsUsual.Admin.Dtos;

namespace BusinessAsUsual.Admin.Services
{
    /// <summary>
    /// Retrieves open Dependabot security alerts for the configured set of GitHub repositories
    /// (BusinessAsUsual, BusinessAsUsual.Android, BusinessAsUsual.iOS) and shapes them into the
    /// DTOs consumed by the Admin dependency dashboard.
    /// </summary>
    public interface IGitHubSecurityService
    {
        /// <summary>
        /// Scans all configured repositories for open Dependabot alerts.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the scan.</param>
        /// <returns>
        /// An aggregated <see cref="DependencyScanResultDto"/>. Individual repository failures
        /// (e.g. Dependabot not enabled, token lacking access) are captured per-repo via
        /// <see cref="RepoVulnerabilitySummaryDto.ScanError"/> rather than throwing, so one bad
        /// repo doesn't blank out the whole dashboard.
        /// </returns>
        Task<DependencyScanResultDto> ScanAllRepositoriesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the full dependency inventory (every resolved package, vulnerable or not)
        /// for all configured repositories via GitHub's dependency-graph SBOM endpoint. Used to
        /// give the dashboard meaningful content even when there are zero open Dependabot alerts.
        /// </summary>
        /// <param name="cancellationToken">Token used to cancel the fetch.</param>
        /// <returns>
        /// An aggregated <see cref="DependencyInventoryResultDto"/>. Individual repository
        /// failures are captured per-repo via <see cref="RepoDependencyInventoryDto.ScanError"/>.
        /// </returns>
        Task<DependencyInventoryResultDto> GetDependencyInventoryAsync(CancellationToken cancellationToken = default);
    }
}
