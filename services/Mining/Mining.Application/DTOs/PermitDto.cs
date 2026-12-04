namespace Mining.Application.DTOs;

public class PermitDto
{
    public Guid Id { get; set; }
    public Guid ExtractionSiteId { get; set; }
    public string? SiteName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? PermitNumber { get; set; }
    public string PermitType { get; set; } = string.Empty;
    public string? IssuingAuthority { get; set; }
    public DateTime IssuedDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int DaysUntilExpiration { get; set; }
}

public class CreatePermitRequest
{
    public Guid ExtractionSiteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? PermitNumber { get; set; }
    public string PermitType { get; set; } = "Operating";
    public string? IssuingAuthority { get; set; }
    public DateTime IssuedDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public string Status { get; set; } = "Active";
    public string? Notes { get; set; }
}

public class UpdatePermitRequest : CreatePermitRequest
{
}
