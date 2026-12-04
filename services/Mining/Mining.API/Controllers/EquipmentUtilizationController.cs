using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/equipment-utilization")]
public class EquipmentUtilizationController : ControllerBase
{
    private readonly IEquipmentUtilizationService _service;

    public EquipmentUtilizationController(IEquipmentUtilizationService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EquipmentUtilizationReadingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EquipmentUtilizationReadingDto>>> GetReadings([FromQuery] Guid? equipmentId)
    {
        var readings = equipmentId.HasValue
            ? await _service.GetByEquipmentIdAsync(equipmentId.Value)
            : await _service.GetAllAsync();
        return Ok(readings);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EquipmentUtilizationReadingDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<EquipmentUtilizationReadingDto>> CreateReading([FromBody] CreateEquipmentUtilizationReadingRequest request)
    {
        var reading = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetReadings), new { equipmentId = reading.EquipmentId }, reading);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteReading(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
