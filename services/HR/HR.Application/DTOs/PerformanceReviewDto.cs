namespace HR.Application.DTOs;

/// <summary>
/// Performance Review Data Transfer Object
/// </summary>
public class PerformanceReviewDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string ReviewerName { get; set; } = string.Empty;
    public string ReviewCycle { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string Status { get; set; } = "NotStarted";
    public int? OverallRating { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public class CreatePerformanceReviewRequest
{
    public Guid EmployeeId { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public string ReviewCycle { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "NotStarted";
    public string Notes { get; set; } = string.Empty;
}

public class UpdatePerformanceReviewRequest
{
    public string ReviewerName { get; set; } = string.Empty;
    public string ReviewCycle { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string Status { get; set; } = "NotStarted";
    public int? OverallRating { get; set; }
    public string Notes { get; set; } = string.Empty;
}
