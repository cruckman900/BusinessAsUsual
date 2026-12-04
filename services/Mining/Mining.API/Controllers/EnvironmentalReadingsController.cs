using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/environmental-readings")]
public class EnvironmentalReadingsController : ControllerBase
{
    private readonly IEnvironmentalReadingService _service;

    public EnvironmentalReadingsController(IEnvironmentalReadingService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EnvironmentalReadingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EnvironmentalReadingDto>>> GetReadings()
    {
        var readings = await _service.GetAllAsync();
        return Ok(readings);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EnvironmentalReadingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnvironmentalReadingDto>> GetReading(Guid id)
    {
        var reading = await _service.GetByIdAsync(id);
        if (reading == null) return NotFound(new { message = $"Environmental reading {id} not found" });
        return Ok(reading);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EnvironmentalReadingDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<EnvironmentalReadingDto>> CreateReading([FromBody] CreateEnvironmentalReadingRequest request)
    {
        var reading = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetReading), new { id = reading.Id }, reading);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(EnvironmentalReadingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnvironmentalReadingDto>> UpdateReading(Guid id, [FromBody] UpdateEnvironmentalReadingRequest request)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteReading(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
