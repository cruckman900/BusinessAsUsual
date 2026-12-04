using BusinessAsUsual.Application.Services;
using BusinessAsUsual.Core.Events;
using BusinessAsUsual.Core.Events.Integration;
using HR.Application.DTOs;
using HR.Domain.Entities;
using HR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HR.Application.Services;

/// <summary>
/// Records time-clock punches into an open work-session timesheet, persisting
/// through <see cref="HRDbContext"/> so every HR.API replica (and every
/// client, regardless of which user is punching) reads/writes the same
/// durable data. Each Timesheet represents a single shift/session rather than
/// a whole calendar day, so an employee may start a new session after an
/// earlier one was submitted the same date (split shifts), and a session that
/// starts at night and ends after midnight spans two calendar dates
/// naturally. Publishes a TimeClockPunched event for every punch so other
/// replicas can also project the punch (see
/// TimeClockPunchedProjectionHandler) even if this request landed on a
/// different instance than the one serving a given HR Timesheets page. When
/// the employee ends their shift (end-day punch) the session is totaled,
/// closed, and a TimesheetSubmitted event is published so Finance can hold it
/// as pending payroll.
/// </summary>
public sealed class TimekeepingService : ITimekeepingService
{
    private const string EndDayAction = "end-day";
    private const string StartDayAction = "start-day";

    // TimekeepingService is registered per-request (Scoped), so a per-instance
    // lock would do nothing to serialize two concurrent requests for the same
    // employee - each request gets its own TimekeepingService/DbContext.
    // GetOrCreateOpenSessionAsync's read-then-later-SaveChanges pattern has no
    // database-level locking of its own (by design, to keep the common,
    // uncontended case fast), so two near-simultaneous punches for the same
    // employee (double-click, client retry, two tabs/devices) can both read
    // the same Timesheet, diverge, and race to save: one wins, the other's
    // SaveChangesAsync hits DbUpdateConcurrencyException or the filtered
    // unique-index violation. The retry loop below recovers from a *single*
    // isolated collision, but does nothing to prevent two requests from
    // genuinely running RecordPunchAsync's read/modify/save sequence
    // interleaved - which can exhaust every retry attempt if the requests
    // keep landing in lockstep. A static, process-wide, per-(CompanyId,
    // EmployeeId) semaphore serializes RecordPunchAsync end-to-end for the
    // same employee, so only one punch at a time is ever read-modify-saved,
    // eliminating the race instead of just retrying through it. All HR.API
    // instances share one process (see Program.cs: single shared
    // HRDbContext/SQLite or SQL Server database, no per-replica state), so a
    // static in-process lock is sufficient here; it would not be sufficient if
    // HR.API were ever scaled out to multiple processes/machines, which would
    // need a distributed lock (e.g. a database-level lock or a
    // Redis/distributed semaphore) instead.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _employeeLocks = new();

    private readonly HRDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IEventBus _eventBus;
    private readonly ILogger<TimekeepingService> _logger;

    public TimekeepingService(
        HRDbContext db,
        ITenantContext tenantContext,
        IEventBus eventBus,
        ILogger<TimekeepingService> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<TimesheetDto> RecordPunchAsync(PunchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var companyId = _tenantContext.CompanyId;

        // Serialize every punch for this (CompanyId, EmployeeId) so only one
        // request at a time ever runs the read-modify-save sequence below -
        // see the comment on _employeeLocks for why this is necessary (the
        // retry loop alone cannot fully eliminate the race between two
        // concurrent punches for the same employee).
        var lockKey = $"{companyId}:{request.EmployeeId}";
        var employeeLock = _employeeLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));

        await employeeLock.WaitAsync(cancellationToken);
        try
        {
            return await RecordPunchCoreAsync(request, companyId, cancellationToken);
        }
        finally
        {
            employeeLock.Release();
        }
    }

    private async Task<TimesheetDto> RecordPunchCoreAsync(PunchRequest request, Guid companyId, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var punchedAtUtc = request.PunchedAtUtc ?? nowUtc;
        var workDate = punchedAtUtc.Date;
        var isStartOfDay = IsStartOfDay(request);

        // A Timesheet is now a single work *session/shift*, not a whole
        // calendar day: employees may legitimately start-day more than once in
        // a date (split shifts), and a shift that starts at 22:00 and ends at
        // 06:00 spans two calendar dates. WorkDate records when the session
        // started and is therefore no longer a lookup key for punches other
        // than start-day.
        //
        // - A start-day punch always opens a brand-new session.
        // - Any other punch (break/lunch/return/extra/end-day) attaches to the
        //   employee's current Open session, wherever/whenever it started,
        //   which is what lets a punch after midnight correctly close out a
        //   shift that began the previous calendar day.
        //
        // GetOrCreateOpenSessionAsync does a find-or-create read followed
        // later by SaveChangesAsync with no locking, so two near-simultaneous
        // start-day punches for the same employee (double-click, retry, or a
        // projection handler write landing in between) can race: both read
        // "no open session", or one request's tracked graph becomes stale
        // relative to a commit that happened between its read and its save. A
        // filtered unique index on Timesheet(CompanyId, EmployeeId) WHERE
        // Status = 'Open' (see HRDbContext) now makes the "two inserts for an
        // open session" case fail fast as a unique constraint violation
        // (surfaced by EF as DbUpdateException) instead of silently creating
        // duplicate open sessions; the "stale update" case still surfaces as
        // DbUpdateConcurrencyException. Retry a few times with a clean change
        // tracker so a losing request simply re-reads the now-current state
        // (which will find the winner's row via the unique index) and
        // re-applies its punch instead of failing the whole HTTP call.
        const int maxAttempts = 5;
        for (var attempt = 1; ; attempt++)
        {
            var sheet = await GetOrCreateOpenSessionAsync(
                companyId, request.EmployeeId, request.EmployeeName, workDate, isStartOfDay, cancellationToken);

            // A duplicate end-day punch (double click, client retry, two tabs)
            // racing against one that already won and committed Submitted
            // status is not a transient conflict to retry - retrying would
            // just create a second open-session Timesheet row and hit the
            // filtered unique index. Treat it as a definitive, non-retryable
            // outcome so the caller gets a clear "already submitted" response
            // instead of a confusing concurrency failure after exhausting
            // retries. This can only happen for non-start-of-day punches,
            // since start-of-day always creates a fresh session above.
            if (!isStartOfDay && sheet.Status == TimesheetStatus.Submitted)
            {
                throw new TimesheetAlreadySubmittedException(sheet.Id, request.EmployeeId, sheet.WorkDate);
            }

            var entry = new TimeEntry
            {
                CompanyId = companyId,
                EmployeeId = request.EmployeeId,
                EmployeeName = request.EmployeeName,
                WorkDate = workDate,
                Action = request.Action,
                IsClockIn = request.IsClockIn,
                PunchedAtUtc = punchedAtUtc
            };
            sheet.Entries.Add(entry);
            // Explicitly track this as a new row. Without this, when `sheet` is
            // an already-tracked, Unchanged Timesheet (i.e. an existing open
            // session rather than one we just created), EF Core's change-tracker
            // heuristic for entities discovered only via navigation fix-up from
            // an Unchanged parent - combined with TimeEntry.Id already being a
            // non-default Guid (set by the property initializer before tracking
            // begins) - infers this brand-new TimeEntry as Unchanged/Modified
            // instead of Added. That produces an UPDATE for a row that doesn't
            // exist yet, which affects 0 rows and surfaces as a misleading
            // DbUpdateConcurrencyException on every retry.
            _db.TimeEntries.Add(entry);
            sheet.TotalWorkedHours = CalculateWorkedHours(sheet);

            if (IsEndOfDay(request))
            {
                sheet.Status = TimesheetStatus.Submitted;
                sheet.SubmittedAtUtc = DateTime.UtcNow;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) when (attempt < maxAttempts && IsConcurrencyOrUniqueConstraintViolation(ex))
            {
                _logger.LogWarning(ex,
                    "Concurrency conflict recording punch '{Action}' for employee {EmployeeId} on {WorkDate} (attempt {Attempt}/{MaxAttempts}); retrying",
                    request.Action, request.EmployeeId, workDate.ToString("yyyy-MM-dd"), attempt, maxAttempts);

                // Detach everything so the next attempt re-reads current state
                // from the database instead of retrying with the same
                // now-invalid tracked entities.
                foreach (var entry2 in _db.ChangeTracker.Entries().ToList())
                {
                    entry2.State = EntityState.Detached;
                }

                // Back off briefly (with jitter, increasing per attempt) before
                // retrying. Without this, two requests racing for the same
                // employee can keep losing to each other in lockstep - each
                // retry fires immediately and re-reads state that the other
                // request hasn't finished committing yet, repeating the same
                // conflict until attempts are exhausted. A short delay gives
                // the winning request's commit time to become visible so the
                // loser's re-read reliably sees final state.
                var delayMs = attempt * 25 + Random.Shared.Next(0, 50);
                await Task.Delay(delayMs, cancellationToken);

                continue;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to record punch '{Action}' for employee {EmployeeId} on {WorkDate}",
                    request.Action, request.EmployeeId, workDate.ToString("yyyy-MM-dd"));
                throw;
            }

            await PublishPunchEventsAsync(sheet, request, companyId, workDate, punchedAtUtc, cancellationToken);
            return MapToDto(sheet);
        }
    }

    /// <summary>
    /// True for the two exception shapes the punch retry loop should recover
    /// from by re-reading current state: EF's own optimistic-concurrency
    /// exception, and a unique-constraint violation on the filtered
    /// Timesheet(CompanyId, EmployeeId) WHERE Status = 'Open' index raised
    /// when two requests both tried to insert a new open session for the same
    /// employee. Any other DbUpdateException (bad data, FK violation, etc.) is
    /// left to propagate.
    /// </summary>
    private static bool IsConcurrencyOrUniqueConstraintViolation(Exception ex) =>
        ex is DbUpdateConcurrencyException ||
        (ex is DbUpdateException && IsUniqueConstraintViolation(ex.InnerException));

    private static bool IsUniqueConstraintViolation(Exception? inner)
    {
        if (inner is null)
        {
            return false;
        }

        // SQLite: "SQLite Error 19: 'UNIQUE constraint failed: ...'"
        // SQL Server: error numbers 2601 (unique index) / 2627 (unique constraint/PK)
        var message = inner.Message;
        if (message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var sqlServerErrorNumberProperty = inner.GetType().GetProperty("Number");
        if (sqlServerErrorNumberProperty?.GetValue(inner) is int number)
        {
            return number is 2601 or 2627;
        }

        return false;
    }

    private async Task PublishPunchEventsAsync(
        Timesheet sheet,
        PunchRequest request,
        Guid companyId,
        DateTime workDate,
        DateTime punchedAtUtc,
        CancellationToken cancellationToken)
    {
        await _eventBus.PublishAsync(new TimeClockPunchedIntegrationEvent
        {
            CompanyId = companyId,
            EmployeeId = request.EmployeeId.ToString(),
            EmployeeName = request.EmployeeName,
            Action = request.Action,
            IsClockIn = request.IsClockIn,
            WorkDate = workDate.ToString("yyyy-MM-dd"),
            PunchedAtUtc = punchedAtUtc
        }, cancellationToken);

        _logger.LogInformation(
            "Recorded punch '{Action}' for employee {EmployeeId} on {WorkDate}",
            request.Action, request.EmployeeId, workDate.ToString("yyyy-MM-dd"));

        if (IsEndOfDay(request))
        {
            await PublishTimesheetSubmittedAsync(sheet, companyId, cancellationToken);
        }
    }

    public async Task<IEnumerable<TimesheetDto>> GetTimesheetsAsync(Guid? employeeId = null)
    {
        var query = _db.Timesheets
            .Include(t => t.Entries)
            .Where(t => t.CompanyId == _tenantContext.CompanyId)
            .AsQueryable();

        if (employeeId.HasValue)
        {
            query = query.Where(t => t.EmployeeId == employeeId.Value);
        }

        var sheets = await query
            .OrderByDescending(t => t.WorkDate)
            .ToListAsync();

        return sheets.Select(MapToDto).ToList();
    }

    public async Task<TimesheetDto?> GetTimesheetByIdAsync(Guid id)
    {
        var sheet = await _db.Timesheets
            .Include(t => t.Entries)
            .FirstOrDefaultAsync(t => t.Id == id && t.CompanyId == _tenantContext.CompanyId);

        return sheet is null ? null : MapToDto(sheet);
    }

    private async Task<Timesheet> GetOrCreateOpenSessionAsync(
        Guid companyId, Guid employeeId, string employeeName, DateTime workDate, bool isStartOfDay, CancellationToken cancellationToken)
    {
        // Always check for an existing Open session first, regardless of
        // isStartOfDay. This is what makes duplicate/racing start-day punches
        // retry-safe: the filtered unique index on Timesheet(CompanyId,
        // EmployeeId) WHERE Status = 'Open' guarantees an employee can have at
        // most one such row at a time, so if two near-simultaneous start-day
        // requests race, the losing insert's retry must find and reuse the
        // winner's now-committed Open row instead of unconditionally trying to
        // insert yet another new one (which would just collide with the same
        // unique index again on every attempt and exhaust retries). Split
        // shifts are unaffected: a start-day punch only attaches to an
        // existing row here when one is still genuinely Open (i.e. a
        // duplicate of this same unresolved punch); once a prior session is
        // Submitted it no longer matches this lookup, so the next start-day
        // click still begins a brand-new session as intended.
        var openSession = await _db.Timesheets
            .Include(t => t.Entries)
            .Where(t => t.CompanyId == companyId && t.EmployeeId == employeeId && t.Status == TimesheetStatus.Open)
            .OrderByDescending(t => t.WorkDate)
            .FirstOrDefaultAsync(cancellationToken);

        if (openSession is not null)
        {
            return openSession;
        }

        if (!isStartOfDay)
        {
            // No open session exists (e.g. a stray "return"/"extra" punch with
            // no preceding start-day, or an end-day punch racing a duplicate
            // that already submitted and whose session is no longer Open).
            // Fall through and look up the most recently submitted session for
            // today so an end-day duplicate can still surface the definitive
            // TimesheetAlreadySubmittedException below instead of silently
            // creating an orphaned new session.
            var recentSubmitted = await _db.Timesheets
                .Include(t => t.Entries)
                .Where(t => t.CompanyId == companyId && t.EmployeeId == employeeId && t.WorkDate == workDate.Date)
                .OrderByDescending(t => t.SubmittedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (recentSubmitted is not null)
            {
                return recentSubmitted;
            }
        }

        var sheet = new Timesheet
        {
            CompanyId = companyId,
            EmployeeId = employeeId,
            EmployeeName = employeeName,
            WorkDate = workDate.Date,
            Status = TimesheetStatus.Open
        };
        _db.Timesheets.Add(sheet);
        return sheet;
    }

    private async Task PublishTimesheetSubmittedAsync(Timesheet sheet, Guid companyId, CancellationToken cancellationToken)
    {
        await _eventBus.PublishAsync(new TimesheetSubmittedIntegrationEvent
        {
            CompanyId = companyId,
            TimesheetId = sheet.Id.ToString(),
            EmployeeId = sheet.EmployeeId.ToString(),
            EmployeeName = sheet.EmployeeName,
            WorkDate = sheet.WorkDate.ToString("yyyy-MM-dd"),
            TotalWorkedHours = sheet.TotalWorkedHours,
            SubmittedAtUtc = sheet.SubmittedAtUtc.Value
        }, cancellationToken);

        _logger.LogInformation(
            "Submitted timesheet {TimesheetId} for employee {EmployeeId}: {Hours} worked hours",
            sheet.Id, sheet.EmployeeId, sheet.TotalWorkedHours);
    }

    private static bool IsEndOfDay(PunchRequest request) =>
        !request.IsClockIn &&
        string.Equals(request.Action, EndDayAction, StringComparison.OrdinalIgnoreCase);

    private static bool IsStartOfDay(PunchRequest request) =>
        request.IsClockIn &&
        string.Equals(request.Action, StartDayAction, StringComparison.OrdinalIgnoreCase);

/// <summary>
/// Thrown when an end-day punch targets a Timesheet that another, racing
/// request has already submitted. This is a definitive business outcome
/// (someone already closed out this day), not a transient conflict, so it is
/// deliberately not retried by RecordPunchAsync and should be surfaced to the
/// caller as a 409 Conflict rather than retried or treated as a 500.
/// </summary>
public sealed class TimesheetAlreadySubmittedException : Exception
{
    public Guid TimesheetId { get; }
    public Guid EmployeeId { get; }
    public DateTime WorkDate { get; }

    public TimesheetAlreadySubmittedException(Guid timesheetId, Guid employeeId, DateTime workDate)
        : base($"Timesheet {timesheetId} for employee {employeeId} on {workDate:yyyy-MM-dd} was already submitted.")
    {
        TimesheetId = timesheetId;
        EmployeeId = employeeId;
        WorkDate = workDate;
    }
}

    /// <summary>
    /// Sums the duration of each clock-in followed by a clock-out. Breaks and
    /// lunch are recorded as clock-outs, so time spent on them is naturally
    /// excluded from the total.
    /// </summary>
    private static decimal CalculateWorkedHours(Timesheet sheet)
    {
        var ordered = sheet.Entries.OrderBy(e => e.PunchedAtUtc).ToList();
        var total = TimeSpan.Zero;
        DateTime? openedAt = null;

        foreach (var entry in ordered)
        {
            if (entry.IsClockIn)
            {
                openedAt ??= entry.PunchedAtUtc;
            }
            else if (openedAt is not null)
            {
                total += entry.PunchedAtUtc - openedAt.Value;
                openedAt = null;
            }
        }

        return Math.Round((decimal)total.TotalHours, 2);
    }

    /// <summary>
    /// Finds the UTC timestamp of the currently-open interval (the most recent
    /// clock-in not yet followed by a clock-out), using the same pairing rules
    /// as <see cref="CalculateWorkedHours"/>. Returns null when there is no
    /// open interval (on a break/lunch, or the session is fully closed).
    /// </summary>
    private static DateTime? FindCurrentOpenSinceUtc(Timesheet sheet)
    {
        var ordered = sheet.Entries.OrderBy(e => e.PunchedAtUtc).ToList();
        DateTime? openedAt = null;

        foreach (var entry in ordered)
        {
            if (entry.IsClockIn)
            {
                openedAt ??= entry.PunchedAtUtc;
            }
            else
            {
                openedAt = null;
            }
        }

        return openedAt;
    }

    private static TimesheetDto MapToDto(Timesheet sheet) => new()
    {
        Id = sheet.Id,
        EmployeeId = sheet.EmployeeId,
        EmployeeName = sheet.EmployeeName,
        WorkDate = sheet.WorkDate,
        TotalWorkedHours = sheet.TotalWorkedHours,
        Status = sheet.Status.ToString(),
        SubmittedAtUtc = sheet.SubmittedAtUtc,
        CurrentOpenSinceUtc = FindCurrentOpenSinceUtc(sheet),
        Entries = sheet.Entries
            .OrderBy(e => e.PunchedAtUtc)
            .Select(e => new TimeEntryDto
            {
                Id = e.Id,
                EmployeeId = e.EmployeeId,
                EmployeeName = e.EmployeeName,
                WorkDate = e.WorkDate,
                Action = e.Action,
                IsClockIn = e.IsClockIn,
                PunchedAtUtc = e.PunchedAtUtc
            })
            .ToList()
    };
}
