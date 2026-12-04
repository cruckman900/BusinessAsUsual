using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using Microsoft.Extensions.Logging;

namespace HR.Application.EventHandlers;

/// <summary>
/// No-op handler for TimeClockPunchedIntegrationEvent.
///
/// This previously re-wrote the same punch into Timesheets/TimeEntries under
/// the assumption that each HR.API replica has its own database that needed to
/// be kept in sync. In this deployment every HR.API instance (and both the
/// SQLite demo provider and the SQL Server production provider) points at a
/// single shared HRDbContext database, so TimekeepingService's direct write
/// already persists the punch exactly once. This handler was therefore a
/// second, independent writer racing the original request on the very same
/// row (same find-open-timesheet-or-create / add-entry / SaveChanges pattern,
/// no coordination between the two), which surfaced as
/// DbUpdateConcurrencyException ("expected 1 row, 0 affected") on nearly every
/// punch once the broker delivered the event.
///
/// Kept as a registered, logged no-op (rather than removing the subscription)
/// so other consumers of TimeClockPunchedIntegrationEvent are unaffected and
/// so a future move to genuinely per-replica databases has an obvious place to
/// reintroduce projection logic.
/// </summary>
public sealed class TimeClockPunchedProjectionHandler : IIntegrationEventHandler<TimeClockPunchedIntegrationEvent>
{
    private readonly ILogger<TimeClockPunchedProjectionHandler> _logger;

    public TimeClockPunchedProjectionHandler(ILogger<TimeClockPunchedProjectionHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleAsync(TimeClockPunchedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Ignoring TimeClockPunchedIntegrationEvent {EventId} for employee {EmployeeId}: punch was already persisted directly by TimekeepingService against the shared HR database.",
            @event.EventId, @event.EmployeeId);
        return Task.CompletedTask;
    }
}
