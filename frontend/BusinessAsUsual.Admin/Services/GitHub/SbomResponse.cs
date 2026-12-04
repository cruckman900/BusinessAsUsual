namespace BusinessAsUsual.Admin.Services.GitHub
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Minimal deserialization models for GitHub's
    /// <c>GET /repos/{owner}/{repo}/dependency-graph/sbom</c> endpoint, which returns an
    /// SPDX-formatted Software Bill of Materials. Only the fields needed to populate the
    /// Admin dependency inventory are mapped. See
    /// https://docs.github.com/en/rest/dependency-graph/sboms for the full schema.
    /// </summary>
    internal sealed class SbomResponse
    {
        [JsonPropertyName("sbom")]
        public SpdxDocument? Sbom { get; set; }
    }

    internal sealed class SpdxDocument
    {
        [JsonPropertyName("packages")]
        public List<SpdxPackage> Packages { get; set; } = new();
    }

    internal sealed class SpdxPackage
    {
        /// <summary>
        /// SPDX package name, typically formatted as "ecosystem:name" or just "name"
        /// depending on the source (e.g. "pip:requests", "actions:checkout", or the root repo itself).
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("versionInfo")]
        public string? VersionInfo { get; set; }

        /// <summary>
        /// External reference identifiers; the one with type "purl" (Package URL) carries the
        /// ecosystem and precise coordinates, e.g. "pkg:nuget/MudBlazor@6.11.0".
        /// </summary>
        [JsonPropertyName("externalRefs")]
        public List<SpdxExternalRef>? ExternalRefs { get; set; }

        [JsonPropertyName("licenseConcluded")]
        public string? LicenseConcluded { get; set; }

        [JsonPropertyName("supplier")]
        public string? Supplier { get; set; }
    }

    internal sealed class SpdxExternalRef
    {
        [JsonPropertyName("referenceCategory")]
        public string? ReferenceCategory { get; set; }

        [JsonPropertyName("referenceType")]
        public string? ReferenceType { get; set; }

        [JsonPropertyName("referenceLocator")]
        public string? ReferenceLocator { get; set; }
    }
}
