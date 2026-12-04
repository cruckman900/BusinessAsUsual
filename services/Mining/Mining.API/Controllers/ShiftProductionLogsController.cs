using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/shift-production-logs")]
public class ShiftProductionLogsController : ControllerBase
{
    private readonly IShiftProductionLogService _service;

    public ShiftProductionLogsController(IShiftProductionLogService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ShiftProductionLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ShiftProductionLogDto>>> GetLogs([FromQuery] Guid? extractionSiteId)
    {
        var logs = extractionSiteId.HasValue
            ? await _service.GetBySiteIdAsync(extractionSiteId.Value)
            : await _service.GetAllAsync();
        return Ok(logs);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ShiftProductionLogDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShiftProductionLogDto>> GetLog(Guid id)
    {
        var log = await _service.GetByIdAsync(id);
        return log == null ? NotFound() : Ok(log);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ShiftProductionLogDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ShiftProductionLogDto>> CreateLog([FromBody] CreateShiftProductionLogRequest request)
    {
        var log = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetLog), new { id = log.Id }, log);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ShiftProductionLogDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ShiftProductionLogDto>> UpdateLog(Guid id, [FromBody] UpdateShiftProductionLogRequest request)
    {
        var log = await _service.UpdateAsync(id, request);
        return Ok(log);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteLog(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
