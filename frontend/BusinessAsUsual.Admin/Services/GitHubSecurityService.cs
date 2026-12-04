using BusinessAsUsual.Admin.Dtos;
using BusinessAsUsual.Admin.Services.GitHub;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BusinessAsUsual.Admin.Services
{
    /// <summary>
    /// Default <see cref="IGitHubSecurityService"/> implementation backed by the GitHub REST API's
    /// Dependabot alerts endpoint. Uses a typed <see cref="HttpClient"/> ("GitHubApi") configured
    /// in <c>Program.cs</c> with the base address, Accept/API-version headers, and bearer token
    /// sourced from the <c>GITHUB_DEPENDENCY_SCAN_TOKEN</c> environment variable.
    /// </summary>
    public class GitHubSecurityService : IGitHubSecurityService
    {
        private static readonly string[] RepoOwnerAndNames =
        {
            "cruckman900/BusinessAsUsual",
            "cruckman900/BusinessAsUsual-Android",
            "cruckman900/BusinessAsUsual-iOS"
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<GitHubSecurityService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="GitHubSecurityService"/> class.
        /// </summary>
        /// <param name="httpClientFactory">Factory used to create the named "GitHubApi" HttpClient.</param>
        /// <param name="logger">Logger used to record per-repository scan failures.</param>
        public GitHubSecurityService(IHttpClientFactory httpClientFactory, ILogger<GitHubSecurityService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<DependencyScanResultDto> ScanAllRepositoriesAsync(CancellationToken cancellationToken = default)
        {
            var result = new DependencyScanResultDto
            {
                ScannedAtUtc = DateTime.UtcNow
            };

            foreach (var fullName in RepoOwnerAndNames)
            {
                var summary = await ScanRepositoryAsync(fullName, cancellationToken);
                result.Repositories.Add(summary);
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<DependencyInventoryResultDto> GetDependencyInventoryAsync(CancellationToken cancellationToken = default)
        {
            var result = new DependencyInventoryResultDto
            {
                ScannedAtUtc = DateTime.UtcNow
            };

            foreach (var fullName in RepoOwnerAndNames)
            {
                var inventory = await GetRepositoryInventoryAsync(fullName, cancellationToken);
                result.Repositories.Add(inventory);
            }

            return result;
        }

        private async Task<RepoDependencyInventoryDto> GetRepositoryInventoryAsync(string fullName, CancellationToken cancellationToken)
        {
            var repoName = fullName.Split('/')[1];

            var inventory = new RepoDependencyInventoryDto
            {
                RepoName = repoName,
                FullName = fullName,
                DependencyGraphUrl = $"https://github.com/{fullName}/network/dependencies"
            };

            try
            {
                var client = _httpClientFactory.CreateClient("GitHubApi");

                var response = await client.GetAsync($"repos/{fullName}/dependency-graph/sbom", cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    throw new InvalidOperationException(
                        $"GitHub API returned {(int)response.StatusCode} {response.ReasonPhrase} for {fullName}: {body}");
                }

                var sbom = await response.Content.ReadFromJsonAsync<SbomResponse>(cancellationToken: cancellationToken);
                MapSbomToInventory(sbom, inventory);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch SBOM for GitHub repository {Repo}", fullName);
                inventory.ScanError = ex.Message;
            }

            return inventory;
        }

        /// <summary>
        /// Converts the raw SPDX SBOM document into the dashboard's <see cref="InventoryPackageDto"/>
        /// rows, parsing the Package URL (purl) external reference to recover the ecosystem and
        /// clean package name/version where available.
        /// </summary>
        private static void MapSbomToInventory(SbomResponse? sbom, RepoDependencyInventoryDto inventory)
        {
            var packages = sbom?.Sbom?.Packages ?? new List<SpdxPackage>();
            var ecosystemCounts = new Dictionary<string, int>();

            foreach (var pkg in packages)
            {
                // Skip the SPDX entry that represents the repository itself (no purl / self-reference).
                var purl = pkg.ExternalRefs?
                    .FirstOrDefault(r => string.Equals(r.ReferenceType, "purl", StringComparison.OrdinalIgnoreCase))
                    ?.ReferenceLocator;

                var (ecosystem, name, version) = ParsePurl(purl, pkg.Name, pkg.VersionInfo);

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                ecosystemCounts[ecosystem] = ecosystemCounts.GetValueOrDefault(ecosystem) + 1;

                inventory.Packages.Add(new InventoryPackageDto
                {
                    PackageName = name,
                    Ecosystem = ecosystem,
                    Version = version,
                    License = string.IsNullOrWhiteSpace(pkg.LicenseConcluded) || pkg.LicenseConcluded == "NOASSERTION"
                        ? null
                        : pkg.LicenseConcluded
                });
            }

            inventory.EcosystemCounts = ecosystemCounts;
        }

        /// <summary>
        /// Parses a Package URL (purl), e.g. <c>pkg:nuget/MudBlazor@6.11.0</c>, into its
        /// ecosystem, name, and version. Falls back to the raw SPDX package name/version when no
        /// purl is present (common for the root repo package itself or GitHub Actions entries).
        /// </summary>
        private static (string Ecosystem, string Name, string Version) ParsePurl(string? purl, string fallbackName, string? fallbackVersion)
        {
            if (string.IsNullOrWhiteSpace(purl) || !purl.StartsWith("pkg:", StringComparison.OrdinalIgnoreCase))
            {
                return ("other", fallbackName, fallbackVersion ?? string.Empty);
            }

            // Format: pkg:<ecosystem>/[<namespace>/]<name>@<version>[?qualifiers][#subpath]
            var withoutScheme = purl.Substring("pkg:".Length);
            var ecosystemSplit = withoutScheme.Split('/', 2);
            if (ecosystemSplit.Length != 2)
                return ("other", fallbackName, fallbackVersion ?? string.Empty);

            var ecosystem = ecosystemSplit[0].ToLowerInvariant();
            var rest = ecosystemSplit[1];

            // Strip qualifiers/subpath if present.
            var hashIndex = rest.IndexOf('#');
            if (hashIndex >= 0) rest = rest.Substring(0, hashIndex);
            var qIndex = rest.IndexOf('?');
            if (qIndex >= 0) rest = rest.Substring(0, qIndex);

            var atIndex = rest.LastIndexOf('@');
            string namePart;
            string version;
            if (atIndex >= 0)
            {
                namePart = rest.Substring(0, atIndex);
                version = Uri.UnescapeDataString(rest.Substring(atIndex + 1));
            }
            else
            {
                namePart = rest;
                version = fallbackVersion ?? string.Empty;
            }

            var name = Uri.UnescapeDataString(namePart);
            return (ecosystem, name, version);
        }

        private async Task<RepoVulnerabilitySummaryDto> ScanRepositoryAsync(string fullName, CancellationToken cancellationToken)
        {
            var repoName = fullName.Split('/')[1];

            var summary = new RepoVulnerabilitySummaryDto
            {
                RepoName = repoName,
                FullName = fullName,
                AlertsUrl = $"https://github.com/{fullName}/security/dependabot"
            };

            try
            {
                var client = _httpClientFactory.CreateClient("GitHubApi");

                var alerts = new List<DependabotAlertResponse>();
                const int perPage = 100;

                // The Dependabot alerts endpoint uses RFC 5988 "Link" header pagination and
                // rejects an explicit `page` parameter ("Pagination using the `page` parameter
                // is not supported."). Follow `rel="next"` links instead of incrementing a page
                // number ourselves.
                string? nextUrl = $"repos/{fullName}/dependabot/alerts?state=open&per_page={perPage}";

                while (nextUrl != null)
                {
                    var response = await client.GetAsync(nextUrl, cancellationToken);

                    if (!response.IsSuccessStatusCode)
                    {
                        var body = await response.Content.ReadAsStringAsync(cancellationToken);
                        throw new InvalidOperationException(
                            $"GitHub API returned {(int)response.StatusCode} {response.ReasonPhrase} for {fullName}: {body}");
                    }

                    var pageResults = await response.Content.ReadFromJsonAsync<List<DependabotAlertResponse>>(
                        cancellationToken: cancellationToken) ?? new List<DependabotAlertResponse>();

                    alerts.AddRange(pageResults);

                    nextUrl = GetNextPageUrl(response);
                }

                MapAlertsToSummary(alerts, summary);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to scan GitHub repository {Repo} for Dependabot alerts", fullName);
                summary.ScanError = ex.Message;
            }

            return summary;
        }

        /// <summary>
        /// Groups raw Dependabot alerts by package name and maps them into the dashboard's
        /// <see cref="VulnerablePackageDto"/> rows, one per distinct package.
        /// </summary>
        private static void MapAlertsToSummary(List<DependabotAlertResponse> alerts, RepoVulnerabilitySummaryDto summary)
        {
            var severityCounts = new Dictionary<string, int>
            {
                ["critical"] = 0,
                ["high"] = 0,
                ["medium"] = 0,
                ["low"] = 0
            };

            var byPackage = alerts
                .Where(a => a.Dependency?.Package != null)
                .GroupBy(a => a.Dependency!.Package!.Name);

            foreach (var group in byPackage)
            {
                var first = group.First();
                var package = first.Dependency!.Package!;

                var dto = new VulnerablePackageDto
                {
                    PackageName = package.Name,
                    Ecosystem = package.Ecosystem,
                    CurrentVersion = ExtractCurrentVersionHint(first.SecurityVulnerability?.VulnerableVersionRange),
                    ManifestPaths = group
                        .Select(a => a.Dependency?.ManifestPath)
                        .Where(p => !string.IsNullOrWhiteSpace(p))
                        .Select(p => p!)
                        .Distinct()
                        .ToList()
                };

                string? minSafe = null;

                foreach (var alert in group)
                {
                    var advisory = alert.SecurityAdvisory;
                    var vuln = alert.SecurityVulnerability;
                    if (advisory == null)
                        continue;

                    var severity = (advisory.Severity ?? "low").ToLowerInvariant();
                    if (severityCounts.ContainsKey(severity))
                        severityCounts[severity]++;

                    dto.Advisories.Add(new AdvisoryDto
                    {
                        GhsaId = advisory.GhsaId,
                        CveId = advisory.CveId,
                        Summary = advisory.Summary,
                        Severity = severity,
                        Url = alert.HtmlUrl,
                        VulnerableVersionRange = vuln?.VulnerableVersionRange,
                        FirstPatchedVersion = vuln?.FirstPatchedVersion?.Identifier
                    });

                    var patched = vuln?.FirstPatchedVersion?.Identifier;
                    if (patched != null && (minSafe == null || CompareVersionsBestEffort(patched, minSafe) > 0))
                    {
                        minSafe = patched;
                    }
                }

                dto.MinimumSafeVersion = minSafe;
                dto.HighestSeverity = RankHighestSeverity(dto.Advisories.Select(a => a.Severity));

                summary.Vulnerabilities.Add(dto);
            }

            summary.SeverityCounts = severityCounts;
        }

        /// <summary>
        /// Extracts the "next" page URL from a GitHub API response's RFC 5988 <c>Link</c> header,
        /// e.g. <c>&lt;https://api.github.com/...&amp;page=2&gt;; rel="next", &lt;...&gt;; rel="last"</c>.
        /// Returns null when there is no next page (Link header absent or no "next" relation).
        /// </summary>
        private static string? GetNextPageUrl(HttpResponseMessage response)
        {
            if (!response.Headers.TryGetValues("Link", out var values))
                return null;

            var linkHeader = string.Join(",", values);

            foreach (var part in linkHeader.Split(','))
            {
                var segment = part.Trim();
                if (!segment.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase))
                    continue;

                var start = segment.IndexOf('<');
                var end = segment.IndexOf('>');
                if (start >= 0 && end > start)
                {
                    return segment.Substring(start + 1, end - start - 1);
                }
            }

            return null;
        }

        /// <summary>
        /// Dependabot alert payloads don't always expose the exact installed version directly;
        /// as a readable fallback this surfaces the vulnerable range (e.g. "&lt; 14.1.1") so the
        /// UI always has something meaningful to show instead of a blank cell.
        /// </summary>
        private static string ExtractCurrentVersionHint(string? vulnerableVersionRange)
            => string.IsNullOrWhiteSpace(vulnerableVersionRange) ? "unknown" : vulnerableVersionRange;

        private static string RankHighestSeverity(IEnumerable<string> severities)
        {
            var order = new[] { "critical", "high", "medium", "low" };
            foreach (var level in order)
            {
                if (severities.Contains(level))
                    return level;
            }
            return "low";
        }

        /// <summary>
        /// Best-effort semantic-ish version comparison used only to pick the "highest" patched
        /// version across multiple advisories for the same package. Falls back to ordinal string
        /// comparison when versions aren't numeric dot-separated (e.g. Swift/Gradle versions).
        /// </summary>
        private static int CompareVersionsBestEffort(string a, string b)
        {
            if (Version.TryParse(a, out var va) && Version.TryParse(b, out var vb))
                return va.CompareTo(vb);

            return string.CompareOrdinal(a, b);
        }
    }
}
