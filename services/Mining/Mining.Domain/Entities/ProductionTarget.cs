namespace Mining.Domain.Entities;

/// <summary>
/// A production tonnage target for a site/material over a given period
/// (daily/weekly/monthly). Actuals are computed by aggregating
/// <see cref="MaterialExtraction.QuantityTons"/> for the same site/material
/// within the period window, rather than duplicated here.
/// </summary>
public class ProductionTarget
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CompanyId { get; set; }

    public Guid ExtractionSiteId { get; set; }
    public ExtractionSite? ExtractionSite { get; set; }

    public string MaterialType { get; set; } = string.Empty;

    public ProductionTargetPeriodType PeriodType { get; set; } = ProductionTargetPeriodType.Daily;

    /// <summary>Start of the period (UTC). The period's end is derived from <see cref="PeriodType"/>.</summary>
    public DateTime PeriodStartUtc { get; set; }

    public double TargetTons { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public enum ProductionTargetPeriodType
{
    Daily,
    Weekly,
    Monthly
}
