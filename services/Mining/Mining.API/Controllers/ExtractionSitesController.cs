using Mining.Application.DTOs;
using Mining.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mining.API.Controllers;

[ApiController]
[Route("api/mining/sites")]
public class ExtractionSitesController : ControllerBase
{
    private readonly IExtractionSiteService _service;
    private readonly ILogger<ExtractionSitesController> _logger;

    public ExtractionSitesController(IExtractionSiteService service, ILogger<ExtractionSitesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ExtractionSiteDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ExtractionSiteDto>>> GetSites()
    {
        var sites = await _service.GetAllAsync();
        return Ok(sites);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ExtractionSiteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExtractionSiteDto>> GetSite(Guid id)
    {
        var site = await _service.GetByIdAsync(id);
        if (site == null) return NotFound(new { message = $"Extraction site {id} not found" });
        return Ok(site);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ExtractionSiteDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ExtractionSiteDto>> CreateSite([FromBody] CreateExtractionSiteRequest request)
    {
        _logger.LogInformation("Creating extraction site {Name}", request.Name);
        var site = await _service.CreateAsync(request);
        return CreatedAtAction(nameof(GetSite), new { id = site.Id }, site);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ExtractionSiteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExtractionSiteDto>> UpdateSite(Guid id, [FromBody] UpdateExtractionSiteRequest request)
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
    public async Task<IActionResult> DeleteSite(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
