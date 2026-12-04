namespace BusinessAsUsual.Admin.Dtos
{
    /// <summary>
    /// Combined view model for the Admin dependency dashboard, pairing the Dependabot
    /// vulnerability scan with the full SBOM-based dependency inventory so the page always has
    /// meaningful content even when there are zero open alerts.
    /// </summary>
    public class DependencyDashboardViewModel
    {
        /// <summary>Most recent vulnerability scan result (open Dependabot alerts).</summary>
        public DependencyScanResultDto Vulnerabilities { get; set; } = new();

        /// <summary>Most recent full dependency inventory (every resolved package via SBOM).</summary>
        public DependencyInventoryResultDto Inventory { get; set; } = new();
    }
}
