using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/maintenance-work-orders")]
public class MaintenanceWorkOrdersController : ControllerBase
{
    private readonly IMaintenanceWorkOrderService _service;

    public MaintenanceWorkOrdersController(IMaintenanceWorkOrderService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MaintenanceWorkOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MaintenanceWorkOrderDto>>> GetWorkOrders()
    {
        var workOrders = await _service.GetAllAsync();
        return Ok(workOrders);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MaintenanceWorkOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceWorkOrderDto>> GetWorkOrder(Guid id)
    {
        var workOrder = await _service.GetByIdAsync(id);
        if (workOrder == null) return NotFound(new { message = $"Maintenance work order {id} not found" });
        return Ok(workOrder);
    }

    [HttpPost]
    [ProducesResponseType(typeof(MaintenanceWorkOrderDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MaintenanceWorkOrderDto>> CreateWorkOrder([FromBody] CreateMaintenanceWorkOrderRequest request)
    {
        var workOrder = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetWorkOrder), new { id = workOrder.Id }, workOrder);
    }

    [HttpPut("{id}/status")]
    [ProducesResponseType(typeof(MaintenanceWorkOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceWorkOrderDto>> UpdateStatus(Guid id, [FromBody] UpdateMaintenanceWorkOrderStatusRequest request)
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
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteWorkOrder(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
