namespace HR.Application.DTOs;

public class TimeEntryDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public string Action { get; set; } = string.Empty;
    public bool IsClockIn { get; set; }
    public DateTime PunchedAtUtc { get; set; }
}

public class TimesheetDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime WorkDate { get; set; }
    public decimal TotalWorkedHours { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? SubmittedAtUtc { get; set; }

    /// <summary>
    /// UTC timestamp of the most recent unmatched clock-in (i.e. the employee
    /// is currently clocked in and this interval has not yet been closed by a
    /// clock-out). Null when there is no currently-open interval (e.g. on a
    /// break/lunch, or the session is fully closed/submitted). Clients add
    /// (now - CurrentOpenSinceUtc) to TotalWorkedHours to display live elapsed
    /// time without re-implementing the clock-in/clock-out pairing logic.
    /// </summary>
    public DateTime? CurrentOpenSinceUtc { get; set; }
    public List<TimeEntryDto> Entries { get; set; } = new();
}
