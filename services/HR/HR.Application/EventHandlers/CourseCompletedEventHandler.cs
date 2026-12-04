using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using HR.Domain.Entities;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HR.Application.EventHandlers;

/// <summary>
/// Handles TrainingCompletedIntegrationEvent from LMS and records training completion
/// in the HR system. Creates a TrainingCompletion record linked to the employee,
/// enabling training history tracking and compliance reporting.
/// </summary>
public sealed class CourseCompletedEventHandler : IIntegrationEventHandler<TrainingCompletedIntegrationEvent>
{
    private readonly HRDbContext _context;
    private readonly ILogger<CourseCompletedEventHandler> _logger;

    public CourseCompletedEventHandler(HRDbContext context, ILogger<CourseCompletedEventHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task HandleAsync(TrainingCompletedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        try
        {
            // Check for idempotency - don't process the same event twice
            var existing = await _context.TrainingCompletions
                .FirstOrDefaultAsync(tc => tc.SourceEventId == @event.EventId, cancellationToken);

            if (existing != null)
            {
                _logger.LogInformation(
                    "Skipping duplicate TrainingCompletedIntegrationEvent {EventId} for employee {EmployeeId} and course {CourseId}",
                    @event.EventId, @event.EmployeeId, @event.CourseId);
                return;
            }

            // Verify employee exists in HR system
            if (!Guid.TryParse(@event.EmployeeId, out var employeeId))
            {
                _logger.LogWarning(
                    "Invalid EmployeeId format {EmployeeId} for course completion event {EventId}",
                    @event.EmployeeId, @event.EventId);
                return;
            }

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

            if (employee == null)
            {
                _logger.LogWarning(
                    "Employee {EmployeeId} not found in HR system for course completion event {EventId}",
                    @event.EmployeeId, @event.EventId);
                return;
            }

            // Create training completion record
            var completion = new TrainingCompletion
            {
                CompanyId = employee.CompanyId,
                EmployeeId = employeeId,
                CourseId = @event.CourseId,
                CourseName = @event.CourseTitle,
                CompletionDate = @event.CompletedDate,
                Score = @event.FinalScore,
                TimeSpentMinutes = @event.DurationMinutes,
                SourceEventId = @event.EventId,
                RecordedAt = DateTime.UtcNow
            };

            _context.TrainingCompletions.Add(completion);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Recorded training completion for employee {EmployeeName} ({EmployeeId}) - Course: {CourseName}, Score: {Score}%, Passed: {Passed}",
                employee.FullName, @event.EmployeeId, @event.CourseTitle, @event.FinalScore, @event.Passed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error handling TrainingCompletedIntegrationEvent {EventId} for employee {EmployeeId} and course {CourseId}",
                @event.EventId, @event.EmployeeId, @event.CourseId);
            throw;
        }
    }
}
