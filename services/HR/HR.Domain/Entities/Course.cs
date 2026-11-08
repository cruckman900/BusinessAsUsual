namespace HR.Domain.Entities;

/// <summary>
/// Represents a training course offered through the HR Training & Development module.
/// </summary>
public class Course
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Tenant/company identifier for multi-tenant isolation
    /// </summary>
    public Guid CompanyId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Instructor { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public int EnrolledCount { get; set; }
    public int Capacity { get; set; }
    public int CompletionRate { get; set; }
    public CourseStatus Status { get; set; } = CourseStatus.Active;
    public string Description { get; set; } = string.Empty;
}

public enum CourseStatus
{
    Active,
    Upcoming,
    Completed,
    Archived
}
