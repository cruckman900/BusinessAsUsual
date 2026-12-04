using LMS.Application.Common;
using LMS.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace LMS.Application.Features.LearningPaths.Commands;

public class UnpublishLearningPathCommand : ICommand<Result>
{
    public Guid PathId { get; set; }
}

public class UnpublishLearningPathCommandHandler : ICommandHandler<UnpublishLearningPathCommand, Result>
{
    private readonly ILearningPathRepository _pathRepository;
    private readonly ILogger<UnpublishLearningPathCommandHandler> _logger;

    public UnpublishLearningPathCommandHandler(
        ILearningPathRepository pathRepository,
        ILogger<UnpublishLearningPathCommandHandler> logger)
    {
        _pathRepository = pathRepository;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(UnpublishLearningPathCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = await _pathRepository.GetByIdAsync(command.PathId, cancellationToken);
            if (path == null)
            {
                return Result.Fail("Learning path not found");
            }

            path.IsPublished = false;
            path.UpdatedAt = DateTime.UtcNow;

            await _pathRepository.UpdateAsync(path, cancellationToken);

            _logger.LogInformation("Learning path unpublished: {PathId} - {Title}", path.Id, path.Title);

            return Result.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unpublishing learning path: {PathId}", command.PathId);
            return Result.Fail($"Error unpublishing learning path: {ex.Message}");
        }
    }
}
