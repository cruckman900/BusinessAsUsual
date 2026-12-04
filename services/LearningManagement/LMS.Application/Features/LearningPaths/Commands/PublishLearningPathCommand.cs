using LMS.Application.Common;
using LMS.Domain.Entities;
using LMS.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace LMS.Application.Features.LearningPaths.Commands;

public class PublishLearningPathCommand : ICommand<Result>
{
    public Guid PathId { get; set; }
}

public class PublishLearningPathCommandHandler : ICommandHandler<PublishLearningPathCommand, Result>
{
    private readonly ILearningPathRepository _pathRepository;
    private readonly ILogger<PublishLearningPathCommandHandler> _logger;

    public PublishLearningPathCommandHandler(
        ILearningPathRepository pathRepository,
        ILogger<PublishLearningPathCommandHandler> logger)
    {
        _pathRepository = pathRepository;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(PublishLearningPathCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = await _pathRepository.GetWithCoursesAsync(command.PathId, cancellationToken);
            if (path == null)
            {
                return Result.Fail("Learning path not found");
            }

            if (!path.Courses.Any())
            {
                return Result.Fail("Cannot publish a learning path without any courses");
            }

            if (path.IsPublished)
            {
                return Result.Fail("Learning path is already published");
            }

            var unpublishedCourses = path.Courses
                .Where(pc => pc.Course.Status != CourseStatus.Published)
                .Select(pc => pc.Course.Title)
                .ToList();

            if (unpublishedCourses.Any())
            {
                return Result.Fail($"All courses must be published before publishing this learning path. Unpublished: {string.Join(", ", unpublishedCourses)}");
            }

            path.IsPublished = true;
            path.UpdatedAt = DateTime.UtcNow;

            await _pathRepository.UpdateAsync(path, cancellationToken);

            _logger.LogInformation("Learning path published: {PathId} - {Title}", path.Id, path.Title);

            return Result.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing learning path: {PathId}", command.PathId);
            return Result.Fail($"Error publishing learning path: {ex.Message}");
        }
    }
}
