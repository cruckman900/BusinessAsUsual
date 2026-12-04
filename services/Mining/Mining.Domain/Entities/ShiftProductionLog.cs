namespace Mining.Domain.Entities;

/// <summary>
/// A shift-level production log entry, capturing crew/shift context plus raw
/// vs. processed/saleable tonnage so yield/recovery rate
/// (SaleableTons / QuantityTons) can be derived per entry, per site, or
/// trended over time alongside <see cref="GradeQuality"/>.
/// </summary>
public class ShiftProductionLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    /// <summary>Optional link back to the extraction batch this shift log corresponds to.</summary>
    public Guid? MaterialExtractionId { get; set; }
    public MaterialExtraction? MaterialExtraction { get; set; }

    public DateTime ShiftDate { get; set; } = DateTime.UtcNow.Date;
    public ShiftType ShiftType { get; set; } = ShiftType.Day;
    public string CrewName { get; set; } = string.Empty;

    public string MaterialType { get; set; } = string.Empty;

    /// <summary>Raw tons extracted during the shift.</summary>
    public double QuantityTons { get; set; }

    /// <summary>Tons that went through processing.</summary>
    public double? ProcessedTons { get; set; }

    /// <summary>Final saleable tons after processing, used to derive yield/recovery rate.</summary>
    public double? SaleableTons { get; set; }

    public string? GradeQuality { get; set; }

    public string? Notes { get; set; }

    public DateTime LoggedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Recovery/yield rate as a percentage (SaleableTons / QuantityTons * 100), or null if not computable.</summary>
    public double? YieldRecoveryRatePercent =>
        SaleableTons.HasValue && QuantityTons > 0
            ? Math.Round(SaleableTons.Value / QuantityTons * 100, 2)
            : null;
}

public enum ShiftType
{
    Day,
    Night,
    Swing
}
