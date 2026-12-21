using Microsoft.AspNetCore.Authorization;
using DormTickets.Api.Dtos;
using DormTickets.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DormTickets.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class BuildingsController : ControllerBase
{
    private readonly IBuildingService _buildings;

    public BuildingsController(IBuildingService buildings)
    {
        _buildings = buildings;
    }

    /// <summary>Lists buildings with their rooms.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<BuildingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<BuildingDto>>> GetAll(CancellationToken ct) =>
        Ok(await _buildings.GetAllAsync(ct));

    /// <summary>Adds a building (name must be unique).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(BuildingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BuildingDto>> Create(BuildingCreateDto dto, CancellationToken ct)
    {
        var created = await _buildings.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
    }
}
