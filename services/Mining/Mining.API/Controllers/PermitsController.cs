using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/permits")]
public class PermitsController : ControllerBase
{
    private readonly IPermitService _service;

    public PermitsController(IPermitService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PermitDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PermitDto>>> GetPermits()
    {
        var permits = await _service.GetAllAsync();
        return Ok(permits);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PermitDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PermitDto>> GetPermit(Guid id)
    {
        var permit = await _service.GetByIdAsync(id);
        if (permit == null) return NotFound(new { message = $"Permit {id} not found" });
        return Ok(permit);
    }

    [HttpPost]
    [ProducesResponseType(typeof(PermitDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PermitDto>> CreatePermit([FromBody] CreatePermitRequest request)
    {
        var permit = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetPermit), new { id = permit.Id }, permit);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(PermitDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PermitDto>> UpdatePermit(Guid id, [FromBody] UpdatePermitRequest request)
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
    public async Task<IActionResult> DeletePermit(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
