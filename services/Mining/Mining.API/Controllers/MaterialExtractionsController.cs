using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/extractions")]
public class MaterialExtractionsController : ControllerBase
{
    private readonly IMaterialExtractionService _service;
    private readonly ILogger<MaterialExtractionsController> _logger;

    public MaterialExtractionsController(IMaterialExtractionService service, ILogger<MaterialExtractionsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MaterialExtractionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MaterialExtractionDto>>> GetExtractions()
    {
        var extractions = await _service.GetAllAsync();
        return Ok(extractions);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MaterialExtractionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaterialExtractionDto>> GetExtraction(Guid id)
    {
        var extraction = await _service.GetByIdAsync(id);
        if (extraction == null) return NotFound(new { message = $"Material extraction {id} not found" });
        return Ok(extraction);
    }

    [HttpPost]
    [ProducesResponseType(typeof(MaterialExtractionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MaterialExtractionDto>> CreateExtraction([FromBody] CreateMaterialExtractionRequest request)
    {
        var extraction = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetExtraction), new { id = extraction.Id }, extraction);
    }

    /// <summary>
    /// Transitions an extraction's status. Setting status to "ReadyForTransport" publishes
    /// the MaterialReadyForTransportIntegrationEvent consumed by Logistics.
    /// </summary>
    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(MaterialExtractionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaterialExtractionDto>> UpdateStatus(Guid id, [FromBody] UpdateMaterialExtractionStatusRequest request)
    {
        try
        {
            _logger.LogInformation("Updating material extraction {Id} status to {Status}", id, request.Status);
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
    public async Task<IActionResult> DeleteExtraction(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
