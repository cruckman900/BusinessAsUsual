using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/equipment")]
public class EquipmentController : ControllerBase
{
    private readonly IEquipmentService _service;
    private readonly ILogger<EquipmentController> _logger;

    public EquipmentController(IEquipmentService service, ILogger<EquipmentController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EquipmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EquipmentDto>>> GetEquipment()
    {
        var equipment = await _service.GetAllAsync();
        return Ok(equipment);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EquipmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentDto>> GetEquipmentItem(Guid id)
    {
        var equipment = await _service.GetByIdAsync(id);
        if (equipment == null) return NotFound(new { message = $"Equipment {id} not found" });
        return Ok(equipment);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EquipmentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<EquipmentDto>> CreateEquipment([FromBody] CreateEquipmentRequest request)
    {
        _logger.LogInformation("Creating equipment {Name}", request.Name);
        var equipment = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetEquipmentItem), new { id = equipment.Id }, equipment);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(EquipmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentDto>> UpdateEquipment(Guid id, [FromBody] UpdateEquipmentRequest request)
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
    public async Task<IActionResult> DeleteEquipment(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
