namespace Mining.Domain.Entities;

/// <summary>
/// An operating permit/license held for an extraction site (e.g. air quality permit,
/// water discharge permit, blasting permit, mining lease). Tracks issuing authority
/// and expiration so renewals can be scheduled before lapsing out of compliance.
/// </summary>
public class Permit
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? PermitNumber { get; set; }
    public PermitType PermitType { get; set; } = PermitType.Operating;
    public string? IssuingAuthority { get; set; }

    public DateTime IssuedDate { get; set; }
    public DateTime ExpirationDate { get; set; }

    public PermitStatus Status { get; set; } = PermitStatus.Active;
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum PermitType
{
    Operating,
    AirQuality,
    WaterDischarge,
    Blasting,
    MiningLease,
    Reclamation,
    Other
}

public enum PermitStatus
{
    Active,
    PendingRenewal,
    Expired,
    Revoked
}
