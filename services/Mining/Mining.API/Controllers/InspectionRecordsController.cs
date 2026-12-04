using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/inspection-records")]
public class InspectionRecordsController : ControllerBase
{
    private readonly IInspectionRecordService _service;

    public InspectionRecordsController(IInspectionRecordService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<InspectionRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<InspectionRecordDto>>> GetRecords([FromQuery] Guid? equipmentId)
    {
        var records = equipmentId.HasValue
            ? await _service.GetByEquipmentIdAsync(equipmentId.Value)
            : await _service.GetAllAsync();
        return Ok(records);
    }

    [HttpPost]
    [ProducesResponseType(typeof(InspectionRecordDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<InspectionRecordDto>> CreateRecord([FromBody] CreateInspectionRecordRequest request)
    {
        var record = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetRecords), new { equipmentId = record.EquipmentId }, record);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteRecord(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
