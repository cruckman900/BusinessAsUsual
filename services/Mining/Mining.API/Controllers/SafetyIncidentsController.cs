using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/safety")]
public class SafetyIncidentsController : ControllerBase
{
    private readonly ISafetyIncidentService _service;
    private readonly ILogger<SafetyIncidentsController> _logger;

    public SafetyIncidentsController(ISafetyIncidentService service, ILogger<SafetyIncidentsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SafetyIncidentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<SafetyIncidentDto>>> GetIncidents()
    {
        var incidents = await _service.GetAllAsync();
        return Ok(incidents);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(SafetyIncidentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SafetyIncidentDto>> GetIncident(Guid id)
    {
        var incident = await _service.GetByIdAsync(id);
        if (incident == null) return NotFound(new { message = $"Safety incident {id} not found" });
        return Ok(incident);
    }

    /// <summary>
    /// Reports a new safety incident. High/Critical severity incidents immediately
    /// publish SafetyIncidentReportedIntegrationEvent, consumed by Logistics to recall
    /// equipment shipments or dispatch priority replacement parts.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SafetyIncidentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SafetyIncidentDto>> CreateIncident([FromBody] CreateSafetyIncidentRequest request)
    {
        _logger.LogWarning("Safety incident reported: {Title} ({Severity})", request.Title, request.Severity);
        var incident = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetIncident), new { id = incident.Id }, incident);
    }

    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(SafetyIncidentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SafetyIncidentDto>> UpdateStatus(Guid id, [FromBody] UpdateSafetyIncidentStatusRequest request)
    {
        try
        {
            var updated = await _service.UpdateStatusAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteIncident(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
