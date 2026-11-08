namespace HR.Application.DTOs;

/// <summary>
/// Course Data Transfer Object
/// </summary>
public class CourseDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Instructor { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public int EnrolledCount { get; set; }
    public int Capacity { get; set; }
    public int CompletionRate { get; set; }
    public string Status { get; set; } = "Active";
    public string Description { get; set; } = string.Empty;
}

public class CreateCourseRequest
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Instructor { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public string Status { get; set; } = "Active";
    public string Description { get; set; } = string.Empty;
}

public class UpdateCourseRequest
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Instructor { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public int EnrolledCount { get; set; }
    public int Capacity { get; set; }
    public int CompletionRate { get; set; }
    public string Status { get; set; } = "Active";
    public string Description { get; set; } = string.Empty;
}
