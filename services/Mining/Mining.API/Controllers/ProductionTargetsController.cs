using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/production-targets")]
public class ProductionTargetsController : ControllerBase
{
    private readonly IProductionTargetService _service;

    public ProductionTargetsController(IProductionTargetService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProductionTargetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductionTargetDto>>> GetTargets([FromQuery] Guid? extractionSiteId)
    {
        var targets = extractionSiteId.HasValue
            ? await _service.GetBySiteIdAsync(extractionSiteId.Value)
            : await _service.GetAllAsync();
        return Ok(targets);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProductionTargetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductionTargetDto>> GetTarget(Guid id)
    {
        var target = await _service.GetByIdAsync(id);
        return target == null ? NotFound() : Ok(target);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProductionTargetDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProductionTargetDto>> CreateTarget([FromBody] CreateProductionTargetRequest request)
    {
        var target = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetTarget), new { id = target.Id }, target);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ProductionTargetDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductionTargetDto>> UpdateTarget(Guid id, [FromBody] UpdateProductionTargetRequest request)
    {
        var target = await _service.UpdateAsync(id, request);
        return Ok(target);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTarget(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
