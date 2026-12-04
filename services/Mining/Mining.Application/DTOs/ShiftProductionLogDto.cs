namespace Mining.Application.DTOs;

public class ShiftProductionLogDto
{
    public Guid Id { get; set; }
    public Guid ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public Guid? MaterialExtractionId { get; set; }
    public DateTime ShiftDate { get; set; }
    public string ShiftType { get; set; } = string.Empty;
    public string CrewName { get; set; } = string.Empty;
    public string MaterialType { get; set; } = string.Empty;
    public double QuantityTons { get; set; }
    public double? ProcessedTons { get; set; }
    public double? SaleableTons { get; set; }
    public string? GradeQuality { get; set; }
    public string? Notes { get; set; }
    public DateTime LoggedAtUtc { get; set; }
    public double? YieldRecoveryRatePercent { get; set; }
}

public class CreateShiftProductionLogRequest
{
    public Guid ExtractionSiteId { get; set; }
    public Guid? MaterialExtractionId { get; set; }
    public DateTime ShiftDate { get; set; }
    public string ShiftType { get; set; } = "Day";
    public string CrewName { get; set; } = string.Empty;
    public string MaterialType { get; set; } = string.Empty;
    public double QuantityTons { get; set; }
    public double? ProcessedTons { get; set; }
    public double? SaleableTons { get; set; }
    public string? GradeQuality { get; set; }
    public string? Notes { get; set; }
}

public class UpdateShiftProductionLogRequest
{
    public Guid? MaterialExtractionId { get; set; }
    public DateTime ShiftDate { get; set; }
    public string ShiftType { get; set; } = "Day";
    public string CrewName { get; set; } = string.Empty;
    public string MaterialType { get; set; } = string.Empty;
    public double QuantityTons { get; set; }
    public double? ProcessedTons { get; set; }
    public double? SaleableTons { get; set; }
    public string? GradeQuality { get; set; }
    public string? Notes { get; set; }
}
