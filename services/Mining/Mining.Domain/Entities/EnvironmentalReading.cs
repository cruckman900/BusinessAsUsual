namespace Mining.Domain.Entities;

/// <summary>
/// A single environmental monitoring reading taken at an extraction site (water
/// discharge, air quality/dust, tailings pond level, noise, etc.). Mining operations
/// are typically required to log these periodically for regulatory compliance.
/// </summary>
public class EnvironmentalReading
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    public EnvironmentalReadingType ReadingType { get; set; } = EnvironmentalReadingType.AirQuality;

    /// <summary>The measured value, e.g. PM2.5 concentration, pH, decibels, or pond level in meters.</summary>
    public double Value { get; set; }

    /// <summary>Unit of measure for <see cref="Value"/>, e.g. "ug/m3", "pH", "dB", "m".</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>Regulatory/internal threshold the reading is compared against, if any.</summary>
    public double? ThresholdValue { get; set; }

    /// <summary>True when <see cref="Value"/> exceeds <see cref="ThresholdValue"/> (compliance breach).</summary>
    public bool IsExceedance { get; set; }

    public string? Notes { get; set; }
    public string? RecordedBy { get; set; }

    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum EnvironmentalReadingType
{
    AirQuality,
    WaterDischarge,
    TailingsPondLevel,
    Noise,
    Vibration,
    Other
}
