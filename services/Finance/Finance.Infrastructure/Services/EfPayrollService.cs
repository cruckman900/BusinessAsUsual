using Finance.Application.DTOs;
using Finance.Application.Services;
using Finance.Domain.Entities;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BusinessAsUsual.Application.Services;

namespace Finance.Infrastructure.Services;

/// <summary>
/// EF-backed replacement for <see cref="PayrollService"/>. Holds timesheets received
/// from HR as pending payroll and produces pay runs on demand, persisted per tenant.
/// </summary>
public sealed class EfPayrollService : IPayrollService
{
    private readonly FinanceDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ILogger<EfPayrollService> _logger;

    public EfPayrollService(FinanceDbContext db, ITenantContext tenant, ILogger<EfPayrollService> logger)
    {
        _db = db;
        _tenant = tenant;
        _logger = logger;
    }

    private IQueryable<ReceivedTimesheet> ScopedTimesheets => _db.ReceivedTimesheets.Where(t => t.CompanyId == _tenant.CompanyId);
    private IQueryable<PayRun> ScopedPayRuns => _db.PayRuns.Include(r => r.Lines).Where(r => r.CompanyId == _tenant.CompanyId);

    public async Task IngestTimesheetAsync(
        Guid companyId,
        string sourceTimesheetId,
        string employeeId,
        string employeeName,
        DateTime workDate,
        decimal totalWorkedHours,
        CancellationToken cancellationToken = default)
    {
        // companyId comes from the event payload rather than ITenantContext:
        // this runs inside a background/broker event-consumer DI scope, which
        // has no HTTP request and therefore no TenantResolutionMiddleware to
        // populate ITenantContext - reading _tenant.CompanyId here would throw
        // "Tenant context has not been resolved".
        var exists = await _db.ReceivedTimesheets
            .Where(t => t.CompanyId == companyId)
            .AnyAsync(t => t.SourceTimesheetId == sourceTimesheetId, cancellationToken);
        if (exists)
        {
            _logger.LogDebug("Duplicate timesheet {SourceTimesheetId} ignored", sourceTimesheetId);
            return;
        }

        var received = new ReceivedTimesheet
        {
            CompanyId = companyId,
            SourceTimesheetId = sourceTimesheetId,
            EmployeeId = employeeId,
            EmployeeName = employeeName,
            WorkDate = workDate,
            TotalWorkedHours = totalWorkedHours
        };

        _db.ReceivedTimesheets.Add(received);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Received timesheet {SourceTimesheetId} for employee {EmployeeId} ({Hours}h) - pending payroll",
            sourceTimesheetId, employeeId, totalWorkedHours);
    }

    public async Task<IEnumerable<PendingTimesheetDto>> GetPendingTimesheetsAsync()
    {
        var result = await ScopedTimesheets.OrderByDescending(t => t.WorkDate).ToListAsync();
        return result.Select(MapPending);
    }

    public async Task DeletePendingTimesheetAsync(string id)
    {
        var timesheet = await ScopedTimesheets.FirstOrDefaultAsync(t => t.Id == id);
        if (timesheet is null)
        {
            return;
        }

        if (timesheet.IsProcessed)
        {
            throw new InvalidOperationException(
                $"Timesheet {id} has already been processed into pay run {timesheet.PayRunId} and cannot be deleted.");
        }

        _db.ReceivedTimesheets.Remove(timesheet);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Deleted stray pending timesheet {Id} ({Hours}h) for employee {EmployeeId}",
            id, timesheet.TotalWorkedHours, timesheet.EmployeeId);
    }

    public async Task<IEnumerable<PayRunDto>> GetPayRunsAsync()
    {
        var result = await ScopedPayRuns.OrderByDescending(r => r.RunDateUtc).ToListAsync();
        return result.Select(MapPayRun);
    }

    public async Task<PayRunDto?> GetPayRunByIdAsync(string id)
    {
        var run = await ScopedPayRuns.FirstOrDefaultAsync(r => r.Id == id);
        return run is null ? null : MapPayRun(run);
    }

    public async Task<PayRunDto> RunPayrollAsync(CancellationToken cancellationToken = default)
    {
        var unprocessed = await ScopedTimesheets.Where(t => !t.IsProcessed).ToListAsync(cancellationToken);
        var rates = await GetRatesInternalAsync();

        var payRun = new PayRun
        {
            CompanyId = _tenant.CompanyId,
            Status = PayRunStatus.Completed,
            PeriodStart = unprocessed.Count > 0 ? unprocessed.Min(t => t.WorkDate) : null,
            PeriodEnd = unprocessed.Count > 0 ? unprocessed.Max(t => t.WorkDate) : null
        };

        foreach (var group in unprocessed.GroupBy(t => t.EmployeeId))
        {
            var hours = group.Sum(t => t.TotalWorkedHours);
            var rate = await GetHourlyRateAsync(group.Key, rates.DefaultHourlyRate);
            var gross = Math.Round(hours * rate, 2);
            var taxes = Math.Round(gross * rates.TaxRate, 2);
            var deductions = Math.Round(gross * rates.DeductionRate, 2);
            var net = gross - taxes - deductions;

            payRun.Lines.Add(new PayRunLine
            {
                PayRunId = payRun.Id,
                EmployeeId = group.Key,
                EmployeeName = group.First().EmployeeName,
                TotalHours = hours,
                HourlyRate = rate,
                GrossPay = gross,
                Taxes = taxes,
                Deductions = deductions,
                NetPay = net,
                TimesheetIds = group.Select(t => t.SourceTimesheetId).ToList()
            });

            foreach (var ts in group)
            {
                ts.IsProcessed = true;
                ts.PayRunId = payRun.Id;
            }
        }

        _db.PayRuns.Add(payRun);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Ran payroll {PayRunId}: {Employees} employees, {Hours}h, {Gross:C} gross, {Net:C} net",
            payRun.Id, payRun.EmployeeCount, payRun.TotalHours, payRun.TotalGrossPay, payRun.TotalNetPay);

        return MapPayRun(payRun);
    }

    public async Task<IEnumerable<EmployeeWageDto>> GetEmployeeWagesAsync()
    {
        var wages = await _db.EmployeeWageRates
            .Where(w => w.CompanyId == _tenant.CompanyId)
            .OrderBy(w => w.EmployeeId)
            .ToListAsync();

        return wages.Select(w => new EmployeeWageDto { EmployeeId = w.EmployeeId, HourlyRate = w.HourlyRate });
    }

    public async Task<PayrollRatesDto> GetPayrollRatesAsync()
    {
        var rates = await GetRatesInternalAsync();
        return new PayrollRatesDto
        {
            DefaultHourlyRate = rates.DefaultHourlyRate,
            TaxRate = rates.TaxRate,
            DeductionRate = rates.DeductionRate
        };
    }

    public async Task UpdateEmployeeWageAsync(string employeeId, decimal hourlyRate)
    {
        var wage = await _db.EmployeeWageRates
            .FirstOrDefaultAsync(w => w.CompanyId == _tenant.CompanyId && w.EmployeeId == employeeId);

        if (wage is null)
        {
            wage = new EmployeeWageRate { CompanyId = _tenant.CompanyId, EmployeeId = employeeId, HourlyRate = hourlyRate };
            _db.EmployeeWageRates.Add(wage);
        }
        else
        {
            wage.HourlyRate = hourlyRate;
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Updated wage for {EmployeeId}: {Rate:C}/hr", employeeId, hourlyRate);
    }

    public async Task UpdatePayrollRatesAsync(decimal? defaultRate, decimal? taxRate, decimal? deductionRate)
    {
        var config = await _db.PayrollConfigs.FirstOrDefaultAsync(c => c.CompanyId == _tenant.CompanyId);
        if (config is null)
        {
            config = new Domain.Entities.PayrollConfig { CompanyId = _tenant.CompanyId };
            _db.PayrollConfigs.Add(config);
        }

        if (defaultRate.HasValue)
        {
            config.DefaultHourlyRate = defaultRate.Value;
            _logger.LogInformation("Updated default hourly rate: {Rate:C}/hr", defaultRate.Value);
        }

        if (taxRate.HasValue)
        {
            config.TaxRate = taxRate.Value;
            _logger.LogInformation("Updated tax rate: {Rate:P}", taxRate.Value);
        }

        if (deductionRate.HasValue)
        {
            config.DeductionRate = deductionRate.Value;
            _logger.LogInformation("Updated deduction rate: {Rate:P}", deductionRate.Value);
        }

        await _db.SaveChangesAsync();
    }

    private async Task<decimal> GetHourlyRateAsync(string employeeId, decimal defaultRate)
    {
        var wage = await _db.EmployeeWageRates
            .FirstOrDefaultAsync(w => w.CompanyId == _tenant.CompanyId && w.EmployeeId == employeeId);
        return wage?.HourlyRate ?? defaultRate;
    }

    private async Task<Domain.Entities.PayrollConfig> GetRatesInternalAsync()
    {
        var config = await _db.PayrollConfigs.FirstOrDefaultAsync(c => c.CompanyId == _tenant.CompanyId);
        return config ?? new Domain.Entities.PayrollConfig { CompanyId = _tenant.CompanyId };
    }

    private static PendingTimesheetDto MapPending(ReceivedTimesheet t) => new()
    {
        Id = t.Id,
        SourceTimesheetId = t.SourceTimesheetId,
        EmployeeId = t.EmployeeId,
        EmployeeName = t.EmployeeName,
        WorkDate = t.WorkDate,
        TotalWorkedHours = t.TotalWorkedHours,
        ReceivedAtUtc = t.ReceivedAtUtc,
        IsProcessed = t.IsProcessed,
        PayRunId = t.PayRunId
    };

    private static PayRunDto MapPayRun(PayRun run) => new()
    {
        Id = run.Id,
        RunDateUtc = run.RunDateUtc,
        PeriodStart = run.PeriodStart,
        PeriodEnd = run.PeriodEnd,
        Status = run.Status.ToString(),
        TotalHours = run.TotalHours,
        TotalGrossPay = run.TotalGrossPay,
        TotalTaxes = run.TotalTaxes,
        TotalDeductions = run.TotalDeductions,
        TotalNetPay = run.TotalNetPay,
        EmployeeCount = run.EmployeeCount,
        Lines = run.Lines.Select(l => new PayRunLineDto
        {
            Id = l.Id,
            EmployeeId = l.EmployeeId,
            EmployeeName = l.EmployeeName,
            TotalHours = l.TotalHours,
            HourlyRate = l.HourlyRate,
            GrossPay = l.GrossPay,
            Taxes = l.Taxes,
            Deductions = l.Deductions,
            NetPay = l.NetPay,
            TimesheetIds = l.TimesheetIds
        }).ToList()
    };
}
