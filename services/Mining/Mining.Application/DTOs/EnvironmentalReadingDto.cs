namespace Mining.Application.DTOs;

public class EnvironmentalReadingDto
{
    public Guid Id { get; set; }
    public Guid ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public string ReadingType { get; set; } = string.Empty;
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public double? ThresholdValue { get; set; }
    public bool IsExceedance { get; set; }
    public string? Notes { get; set; }
    public string? RecordedBy { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

public class CreateEnvironmentalReadingRequest
{
    public Guid ExtractionSiteId { get; set; }
    public string ReadingType { get; set; } = "AirQuality";
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public double? ThresholdValue { get; set; }
    public string? Notes { get; set; }
    public string? RecordedBy { get; set; }
    public DateTime? RecordedAtUtc { get; set; }
}

public class UpdateEnvironmentalReadingRequest : CreateEnvironmentalReadingRequest
{
}
