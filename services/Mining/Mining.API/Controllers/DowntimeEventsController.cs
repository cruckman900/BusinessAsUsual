using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/downtime-events")]
public class DowntimeEventsController : ControllerBase
{
    private readonly IDowntimeEventService _service;

    public DowntimeEventsController(IDowntimeEventService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DowntimeEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<DowntimeEventDto>>> GetEvents([FromQuery] Guid? equipmentId)
    {
        var events = equipmentId.HasValue
            ? await _service.GetByEquipmentIdAsync(equipmentId.Value)
            : await _service.GetAllAsync();
        return Ok(events);
    }

    [HttpGet("reliability-metrics")]
    [ProducesResponseType(typeof(IEnumerable<EquipmentReliabilityMetricsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EquipmentReliabilityMetricsDto>>> GetReliabilityMetrics()
    {
        var metrics = await _service.GetReliabilityMetricsAsync();
        return Ok(metrics);
    }

    [HttpPost]
    [ProducesResponseType(typeof(DowntimeEventDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<DowntimeEventDto>> CreateEvent([FromBody] CreateDowntimeEventRequest request)
    {
        var downtimeEvent = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetEvents), new { equipmentId = downtimeEvent.EquipmentId }, downtimeEvent);
    }

    [HttpPut("{id}/resolve")]
    [ProducesResponseType(typeof(DowntimeEventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DowntimeEventDto>> ResolveEvent(Guid id, [FromBody] ResolveDowntimeEventRequest request)
    {
        try
        {
            var resolved = await _service.ResolveAsync(id, request);
            return Ok(resolved);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteEvent(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
