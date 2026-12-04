using LMS.Application.Common;
using LMS.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace LMS.Application.Features.LearningPaths.Commands;

public class DeleteLearningPathCommand : ICommand<Result>
{
    public Guid PathId { get; set; }
}

public class DeleteLearningPathCommandHandler : ICommandHandler<DeleteLearningPathCommand, Result>
{
    private readonly ILearningPathRepository _pathRepository;
    private readonly ILogger<DeleteLearningPathCommandHandler> _logger;

    public DeleteLearningPathCommandHandler(
        ILearningPathRepository pathRepository,
        ILogger<DeleteLearningPathCommandHandler> logger)
    {
        _pathRepository = pathRepository;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(DeleteLearningPathCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var path = await _pathRepository.GetByIdAsync(command.PathId, cancellationToken);
            if (path == null)
            {
                return Result.Fail("Learning path not found");
            }

            await _pathRepository.DeleteAsync(command.PathId, cancellationToken);

            _logger.LogInformation("Learning path deleted: {PathId} - {Title}", path.Id, path.Title);

            return Result.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting learning path: {PathId}", command.PathId);
            return Result.Fail($"Error deleting learning path: {ex.Message}");
        }
    }
}
