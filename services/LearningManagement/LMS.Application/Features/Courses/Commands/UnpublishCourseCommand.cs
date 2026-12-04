using LMS.Application.Common;

namespace LMS.Application.Features.Courses.Commands;

public class UnpublishCourseCommand : ICommand<Result>
{
    public Guid CourseId { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
}
