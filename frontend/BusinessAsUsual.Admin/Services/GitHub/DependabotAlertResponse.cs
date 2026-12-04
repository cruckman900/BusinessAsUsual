using System.Text.Json.Serialization;

namespace BusinessAsUsual.Admin.Services.GitHub
{
    /// <summary>
    /// Raw deserialization models for the GitHub REST API's
    /// <c>GET /repos/{owner}/{repo}/dependabot/alerts</c> endpoint. Intentionally minimal —
    /// only the fields the dependency dashboard needs are mapped. See
    /// https://docs.github.com/en/rest/dependabot/alerts for the full schema.
    /// </summary>
    internal sealed class DependabotAlertResponse
    {
        [JsonPropertyName("number")]
        public int Number { get; set; }

        [JsonPropertyName("state")]
        public string State { get; set; } = string.Empty;

        [JsonPropertyName("dependency")]
        public DependabotDependency? Dependency { get; set; }

        [JsonPropertyName("security_advisory")]
        public DependabotAdvisory? SecurityAdvisory { get; set; }

        [JsonPropertyName("security_vulnerability")]
        public DependabotVulnerability? SecurityVulnerability { get; set; }

        [JsonPropertyName("html_url")]
        public string HtmlUrl { get; set; } = string.Empty;
    }

    internal sealed class DependabotDependency
    {
        [JsonPropertyName("package")]
        public DependabotPackage? Package { get; set; }

        [JsonPropertyName("manifest_path")]
        public string? ManifestPath { get; set; }
    }

    internal sealed class DependabotPackage
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("ecosystem")]
        public string Ecosystem { get; set; } = string.Empty;
    }

    internal sealed class DependabotAdvisory
    {
        [JsonPropertyName("ghsa_id")]
        public string GhsaId { get; set; } = string.Empty;

        [JsonPropertyName("cve_id")]
        public string? CveId { get; set; }

        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;

        [JsonPropertyName("severity")]
        public string Severity { get; set; } = "low";
    }

    internal sealed class DependabotVulnerability
    {
        [JsonPropertyName("vulnerable_version_range")]
        public string? VulnerableVersionRange { get; set; }

        [JsonPropertyName("first_patched_version")]
        public DependabotPatchedVersion? FirstPatchedVersion { get; set; }

        [JsonPropertyName("package")]
        public DependabotPackage? Package { get; set; }
    }

    internal sealed class DependabotPatchedVersion
    {
        [JsonPropertyName("identifier")]
        public string? Identifier { get; set; }
    }

    /// <summary>
    /// The "vulnerable version(s) in use" aren't directly on the alert object in a single field —
    /// GitHub only exposes the manifest's resolved dependency without an explicit "current
    /// version" field on older API versions. Newer alert payloads may include it under
    /// <c>dependency.package</c>; if a future GitHub API revision adds a direct "version" field,
    /// map it here. For now the service falls back to parsing the vulnerable_version_range.
    /// </summary>
}
