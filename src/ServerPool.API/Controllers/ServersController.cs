using Microsoft.AspNetCore.Mvc;
using ServerPool.Application.DTOs;
using ServerPool.Application.Interfaces;

namespace ServerPool.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServersController : ControllerBase
{
    private readonly IServerService _service;
    private readonly ILogger<ServersController> _logger;

    public ServersController(IServerService service, ILogger<ServersController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ServerDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddServer([FromBody] AddServerRequest request, CancellationToken ct)
    {
        var result = await _service.AddServerAsync(request, ct);
        return CreatedAtAction(nameof(GetStatus), new { id = result.Id }, result);
    }

    [HttpGet("available")]
    [ProducesResponseType(typeof(List<ServerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailable([FromQuery] ServerFilterRequest filter, CancellationToken ct)
    {
        var result = await _service.GetAvailableServersAsync(filter, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/rent")]
    [ProducesResponseType(typeof(ServerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RentServer(Guid id, [FromBody] RentServerRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _service.RentServerAsync(id, request.RentedBy, ct);
            var dto = new ServerDto
            {
                Id = result.Server.Id,
                Name = result.Server.Name,
                OsName = result.Server.OsName,
                RamGb = result.Server.RamGb,
                DiskGb = result.Server.DiskGb,
                CpuCores = result.Server.CpuCores,
                Status = result.Server.Status.ToString(),
                RentedBy = result.Server.RentedBy
            };

            if (result.IsImmediate)
                return Ok(dto);

            return Accepted(new { message = "Server is booting. Use GET /api/servers/{id}/status to check readiness.", server = dto });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPost("{id:guid}/release")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReleaseServer(Guid id, CancellationToken ct)
    {
        try
        {
            await _service.ReleaseServerAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpGet("{id:guid}/status")]
    [ProducesResponseType(typeof(ServerStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetServerStatusAsync(id, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
