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

    /// <summary>Lists buildings with their rooms (public: the registration form needs it).</summary>
    [HttpGet]
    [AllowAnonymous]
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

    /// <summary>Deletes a building and its (empty) rooms; 409 when any room has residents or tickets.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _buildings.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Adds a room to the building (number must be unique within the building).</summary>
    [HttpPost("{id:int}/rooms")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RoomDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomDto>> AddRoom(int id, RoomCreateDto dto, CancellationToken ct)
    {
        var room = await _buildings.AddRoomAsync(id, dto, ct);
        return Created($"/api/rooms/{room.Id}", room);
    }
}
