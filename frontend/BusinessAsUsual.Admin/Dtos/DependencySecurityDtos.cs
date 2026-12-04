namespace BusinessAsUsual.Admin.Dtos
{
    /// <summary>
    /// Aggregated dependency/vulnerability scan results across all configured GitHub repositories
    /// (BusinessAsUsual, BusinessAsUsual.Android, BusinessAsUsual.iOS). Produced by
    /// <see cref="Services.IGitHubSecurityService"/> and cached by the background scan host.
    /// </summary>
    public class DependencyScanResultDto
    {
        /// <summary>UTC time this scan completed.</summary>
        public DateTime ScannedAtUtc { get; set; }

        /// <summary>One summary + vulnerability list per repository scanned.</summary>
        public List<RepoVulnerabilitySummaryDto> Repositories { get; set; } = new();

        /// <summary>Total open alerts across all repos, for a single at-a-glance number.</summary>
        public int TotalOpenAlerts => Repositories.Sum(r => r.Vulnerabilities.Count);

        /// <summary>True if the most recent scan attempt failed for one or more repos (partial/stale data may be shown).</summary>
        public bool HasErrors => Repositories.Any(r => r.ScanError != null);
    }

    /// <summary>
    /// Vulnerability summary for a single GitHub repository.
    /// </summary>
    public class RepoVulnerabilitySummaryDto
    {
        /// <summary>Repository name, e.g. "BusinessAsUsual".</summary>
        public string RepoName { get; set; } = string.Empty;

        /// <summary>Full "owner/repo" slug used for GitHub links.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Direct link to the repo's Dependabot alerts page.</summary>
        public string AlertsUrl { get; set; } = string.Empty;

        /// <summary>Open vulnerability alerts for this repo, one row per affected package+advisory.</summary>
        public List<VulnerablePackageDto> Vulnerabilities { get; set; } = new();

        /// <summary>Count of open alerts by severity ("critical"/"high"/"medium"/"low"), lower-cased.</summary>
        public Dictionary<string, int> SeverityCounts { get; set; } = new();

        /// <summary>Non-null if this repo's scan failed (e.g. Dependabot not enabled, auth error). UI should show this inline rather than silently omitting the repo.</summary>
        public string? ScanError { get; set; }
    }

    /// <summary>
    /// A single vulnerable dependency finding: the package, its current version, every open
    /// advisory affecting it, and the minimum version that resolves all of them.
    /// </summary>
    public class VulnerablePackageDto
    {
        /// <summary>Package/library name, e.g. "MudBlazor".</summary>
        public string PackageName { get; set; } = string.Empty;

        /// <summary>GitHub's ecosystem identifier, e.g. "nuget", "gradle/maven", "swift", "pip".</summary>
        public string Ecosystem { get; set; } = string.Empty;

        /// <summary>The version currently in use that triggered the alert(s).</summary>
        public string CurrentVersion { get; set; } = string.Empty;

        /// <summary>
        /// The lowest version that is NOT affected by any of <see cref="Advisories"/> for this
        /// package in this repo. Rendered as e.g. "14.1.1+". Null if GitHub has no patched
        /// version yet for one or more advisories (no fix available).
        /// </summary>
        public string? MinimumSafeVersion { get; set; }

        /// <summary>All open advisories currently affecting this package+version in this repo.</summary>
        public List<AdvisoryDto> Advisories { get; set; } = new();

        /// <summary>Highest severity among <see cref="Advisories"/> ("critical" > "high" > "medium" > "low").</summary>
        public string HighestSeverity { get; set; } = "low";

        /// <summary>
        /// Manifest path(s) within the repo where this package was found (e.g. csproj file,
        /// build.gradle, Podfile). Helps answer "what projects need upgraded."
        /// </summary>
        public List<string> ManifestPaths { get; set; } = new();
    }

    /// <summary>
    /// A single security advisory (GHSA/CVE) backing a <see cref="VulnerablePackageDto"/> finding.
    /// </summary>
    public class AdvisoryDto
    {
        /// <summary>GitHub Security Advisory id, e.g. "GHSA-xxxx-xxxx-xxxx".</summary>
        public string GhsaId { get; set; } = string.Empty;

        /// <summary>CVE id if one has been assigned, e.g. "CVE-2025-12345".</summary>
        public string? CveId { get; set; }

        /// <summary>Short human-readable summary of the vulnerability.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Severity as reported by GitHub: "critical", "high", "medium", or "low".</summary>
        public string Severity { get; set; } = "low";

        /// <summary>Link to the full advisory on GitHub.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>The version range affected by this specific advisory, e.g. "&lt; 14.1.1".</summary>
        public string? VulnerableVersionRange { get; set; }

        /// <summary>The first version that is not affected by this specific advisory, if known.</summary>
        public string? FirstPatchedVersion { get; set; }
    }

    /// <summary>
    /// Full dependency inventory for a single repository, sourced from GitHub's dependency-graph
    /// SBOM (Software Bill of Materials) endpoint. Unlike <see cref="RepoVulnerabilitySummaryDto"/>,
    /// this includes every resolved package regardless of vulnerability status, so the dashboard
    /// still shows meaningful content for repositories with zero open alerts.
    /// </summary>
    public class RepoDependencyInventoryDto
    {
        /// <summary>Repository name, e.g. "BusinessAsUsual".</summary>
        public string RepoName { get; set; } = string.Empty;

        /// <summary>Full "owner/repo" slug.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Direct link to the repo's dependency graph page.</summary>
        public string DependencyGraphUrl { get; set; } = string.Empty;

        /// <summary>Every package resolved by GitHub's dependency graph for this repository.</summary>
        public List<InventoryPackageDto> Packages { get; set; } = new();

        /// <summary>Count of packages grouped by ecosystem (e.g. "nuget", "npm", "gradle"), for a quick breakdown.</summary>
        public Dictionary<string, int> EcosystemCounts { get; set; } = new();

        /// <summary>Non-null if the SBOM fetch failed for this repo (e.g. dependency graph not enabled, auth error).</summary>
        public string? ScanError { get; set; }
    }

    /// <summary>
    /// A single resolved package entry from a repository's SBOM, independent of whether it has
    /// any known vulnerabilities.
    /// </summary>
    public class InventoryPackageDto
    {
        /// <summary>Package/library name, e.g. "MudBlazor".</summary>
        public string PackageName { get; set; } = string.Empty;

        /// <summary>Ecosystem identifier parsed from the package URL (purl), e.g. "nuget", "npm", "gradle", "pip", "swift".</summary>
        public string Ecosystem { get; set; } = string.Empty;

        /// <summary>Resolved version in use, e.g. "6.11.0". Empty if GitHub could not determine a version.</summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>Concluded license identifier if GitHub detected one (e.g. "MIT", "Apache-2.0"), or null if unknown.</summary>
        public string? License { get; set; }
    }

    /// <summary>
    /// Aggregated dependency inventory across all configured GitHub repositories. Produced by
    /// <see cref="Services.IGitHubSecurityService.GetDependencyInventoryAsync"/> and cached
    /// alongside the vulnerability scan results.
    /// </summary>
    public class DependencyInventoryResultDto
    {
        /// <summary>UTC time this inventory fetch completed.</summary>
        public DateTime ScannedAtUtc { get; set; }

        /// <summary>One inventory per repository.</summary>
        public List<RepoDependencyInventoryDto> Repositories { get; set; } = new();

        /// <summary>Total distinct packages across all repos (not de-duplicated across repos, since versions may differ).</summary>
        public int TotalPackages => Repositories.Sum(r => r.Packages.Count);
    }
}
