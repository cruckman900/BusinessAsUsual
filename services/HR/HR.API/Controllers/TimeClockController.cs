using HR.Application.DTOs;
using HR.Application.Services;
using Microsoft.AspNetCore.Mvc;
using static HR.Application.Services.TimekeepingService;

namespace HR.API.Controllers;

/// <summary>
/// Time-clock endpoints. The frontend clock widget posts punches here; HR
/// records the timesheet and publishes integration events to drive the
/// HR -> Finance payroll flow.
/// </summary>
[ApiController]
[Route("api/hr/timeclock")]
public class TimeClockController : ControllerBase
{
    private readonly ITimekeepingService _timekeepingService;
    private readonly ILogger<TimeClockController> _logger;

    public TimeClockController(ITimekeepingService timekeepingService, ILogger<TimeClockController> logger)
    {
        _timekeepingService = timekeepingService;
        _logger = logger;
    }

    /// <summary>
    /// Record a time-clock punch (clock in/out for start of day, break, lunch,
    /// return, end of day, or extra hours).
    /// </summary>
    [HttpPost("punch")]
    [ProducesResponseType(typeof(TimesheetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TimesheetDto>> Punch([FromBody] PunchRequest request)
    {
        if (request.EmployeeId == Guid.Empty)
        {
            return BadRequest(new { message = "EmployeeId is required" });
        }

        _logger.LogInformation("Punch '{Action}' for employee {EmployeeId}", request.Action, request.EmployeeId);

        try
        {
            var timesheet = await _timekeepingService.RecordPunchAsync(request);
            return Ok(timesheet);
        }
        catch (TimesheetAlreadySubmittedException ex)
        {
            // Another request (double click, retry, duplicate tab) already
            // closed out this employee's timesheet for the day. This is a
            // definitive business outcome, not a transient failure, so it is
            // surfaced as 409 Conflict rather than a 500 - the client can
            // treat it as "already recorded" and reconcile from the server.
            _logger.LogInformation(ex,
                "Duplicate end-day punch rejected for employee {EmployeeId}: timesheet {TimesheetId} already submitted",
                request.EmployeeId, ex.TimesheetId);
            return Conflict(new { message = ex.Message, timesheetId = ex.TimesheetId });
        }
    }

    /// <summary>
    /// Get timesheets, optionally filtered by employee.
    /// </summary>
    [HttpGet("timesheets")]
    [ProducesResponseType(typeof(IEnumerable<TimesheetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TimesheetDto>>> GetTimesheets([FromQuery] Guid? employeeId = null)
    {
        var timesheets = await _timekeepingService.GetTimesheetsAsync(employeeId);
        return Ok(timesheets);
    }

    /// <summary>
    /// Get a single timesheet by id.
    /// </summary>
    [HttpGet("timesheets/{id}")]
    [ProducesResponseType(typeof(TimesheetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TimesheetDto>> GetTimesheet(Guid id)
    {
        var timesheet = await _timekeepingService.GetTimesheetByIdAsync(id);
        if (timesheet == null)
        {
            return NotFound(new { message = $"Timesheet with ID {id} not found" });
        }

        return Ok(timesheet);
    }
}
