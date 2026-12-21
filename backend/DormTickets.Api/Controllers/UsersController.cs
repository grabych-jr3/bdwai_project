using Microsoft.AspNetCore.Authorization;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DormTickets.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    /// <summary>Lists users, optionally filtered by role (Resident, Staff, Admin).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserDto>>> GetAll([FromQuery] UserRole? role, CancellationToken ct) =>
        Ok(await _users.GetAllAsync(role, ct));

    /// <summary>Lists registrations waiting for approval.</summary>
    [HttpGet("pending")]
    [ProducesResponseType(typeof(List<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserDto>>> GetPending(CancellationToken ct) =>
        Ok(await _users.GetPendingAsync(ct));

    /// <summary>Approves a registered account so that the user can sign in.</summary>
    [HttpPost("{id:int}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    {
        await _users.ApproveAsync(id, ct);
        return NoContent();
    }

    /// <summary>Rejects a registration (deletes the account); only for accounts that are not approved yet.</summary>
    [HttpDelete("{id:int}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reject(int id, CancellationToken ct)
    {
        await _users.RejectAsync(id, ct);
        return NoContent();
    }
}
