namespace Mining.Application.DTOs;

public class ProductionTargetDto
{
    public Guid Id { get; set; }
    public Guid ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public string PeriodType { get; set; } = string.Empty;
    public DateTime PeriodStartUtc { get; set; }
    public DateTime PeriodEndUtc { get; set; }
    public double TargetTons { get; set; }

    /// <summary>Sum of QuantityTons from MaterialExtraction within [PeriodStartUtc, PeriodEndUtc) for the same site/material.</summary>
    public double ActualTons { get; set; }
    public double VarianceTons { get; set; }
    public double? VariancePercent { get; set; }
}

public class CreateProductionTargetRequest
{
    public Guid ExtractionSiteId { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public string PeriodType { get; set; } = "Daily";
    public DateTime PeriodStartUtc { get; set; }
    public double TargetTons { get; set; }
}

public class UpdateProductionTargetRequest
{
    public string MaterialType { get; set; } = string.Empty;
    public string PeriodType { get; set; } = "Daily";
    public DateTime PeriodStartUtc { get; set; }
    public double TargetTons { get; set; }
}
