using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining")]
public class MiningComplianceController : ControllerBase
{
    private readonly IMiningAuditLogService _auditLogService;
    private readonly IRegulatoryReportService _reportService;

    public MiningComplianceController(IMiningAuditLogService auditLogService, IRegulatoryReportService reportService)
    {
        _auditLogService = auditLogService;
        _reportService = reportService;
    }

    [HttpGet("audit-log")]
    public async Task<IActionResult> GetAuditLog()
    {
        var entries = await _auditLogService.GetAllAsync();
        return Ok(entries);
    }

    [HttpGet("audit-log/{entityType}/{entityId}")]
    public async Task<IActionResult> GetAuditLogForEntity(string entityType, Guid entityId)
    {
        var entries = await _auditLogService.GetByEntityAsync(entityType, entityId);
        return Ok(entries);
    }

    [HttpGet("reports/environmental-readings/export")]
    public async Task<IActionResult> ExportEnvironmentalReadings()
    {
        var csv = await _reportService.ExportEnvironmentalReadingsCsvAsync();
        return File(csv, "text/csv", "environmental-readings.csv");
    }

    [HttpGet("reports/permits/export")]
    public async Task<IActionResult> ExportPermits()
    {
        var csv = await _reportService.ExportPermitsCsvAsync();
        return File(csv, "text/csv", "permits.csv");
    }

    [HttpGet("reports/safety-incidents/export")]
    public async Task<IActionResult> ExportSafetyIncidents()
    {
        var csv = await _reportService.ExportSafetyIncidentsCsvAsync();
        return File(csv, "text/csv", "safety-incidents.csv");
    }
}
