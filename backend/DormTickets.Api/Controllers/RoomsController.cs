using DormTickets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormTickets.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize(Roles = "Admin")]
public class RoomsController : ControllerBase
{
    private readonly IBuildingService _buildings;

    public RoomsController(IBuildingService buildings)
    {
        _buildings = buildings;
    }

    /// <summary>Deletes a room; 409 when it has residents or tickets.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _buildings.DeleteRoomAsync(id, ct);
        return NoContent();
    }
}
