namespace HR.Domain.Entities;

/// <summary>
/// Represents a performance review for an employee, tracked through the review cycle.
/// </summary>
public class PerformanceReview
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Tenant/company identifier for multi-tenant isolation
    /// </summary>
    public Guid CompanyId { get; set; }

    /// <summary>
    /// Foreign key to Employee being reviewed
    /// </summary>
    public Guid EmployeeId { get; set; }

    /// <summary>
    /// Navigation property to Employee
    /// </summary>
    public Employee? Employee { get; set; }

    public string ReviewerName { get; set; } = string.Empty;
    public string ReviewCycle { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public PerformanceReviewStatus Status { get; set; } = PerformanceReviewStatus.NotStarted;
    public int? OverallRating { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public enum PerformanceReviewStatus
{
    NotStarted,
    InProgress,
    Completed,
    Overdue
}
