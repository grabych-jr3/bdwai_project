using Microsoft.AspNetCore.Authorization;
using DormTickets.Api.Dtos;
using DormTickets.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DormTickets.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _tickets;

    public TicketsController(ITicketService tickets)
    {
        _tickets = tickets;
    }

    /// <summary>Lists tickets, optionally filtered by status, priority, building, category, people or text. Staff: scope=mine (default) or scope=available (New, not assigned).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<TicketListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TicketListItemDto>>> GetAll([FromQuery] TicketFilter filter, CancellationToken ct) =>
        Ok(await _tickets.GetAllAsync(filter, ct));

    /// <summary>Returns a ticket with its comments and status history.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailsDto>> GetById(int id, CancellationToken ct) =>
        Ok(await _tickets.GetByIdAsync(id, ct));

    /// <summary>Creates a new ticket with status New (resident: own; admin: on behalf of ReporterId). The room comes from the reporter.</summary>
    [HttpPost]
    [Authorize(Roles = "Resident,Admin")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailsDto>> Create(TicketCreateDto dto, CancellationToken ct)
    {
        var created = await _tickets.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Updates title, description, category and priority of an open ticket.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Resident,Admin")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Update(int id, TicketUpdateDto dto, CancellationToken ct) =>
        Ok(await _tickets.UpdateAsync(id, dto, ct));

    /// <summary>Deletes a ticket that is New or Rejected.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _tickets.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Changes the status (InProgress, Resolved, Rejected). Assign and close have dedicated endpoints.</summary>
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Staff,Admin")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> ChangeStatus(int id, TicketStatusChangeDto dto, CancellationToken ct) =>
        Ok(await _tickets.ChangeStatusAsync(id, dto.Status, ct));

    /// <summary>Assigns a New ticket, or reassigns an Assigned one, to a staff member (the least busy one when StaffId is omitted).</summary>
    [HttpPost("{id:int}/assign")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Assign(int id, TicketAssignDto dto, CancellationToken ct) =>
        Ok(await _tickets.AssignAsync(id, dto.StaffId, ct));

    /// <summary>Staff takes a New, unassigned ticket (it becomes Assigned to the caller); 409 when it is already taken.</summary>
    [HttpPost("{id:int}/take")]
    [Authorize(Roles = "Staff")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Take(int id, CancellationToken ct) =>
        Ok(await _tickets.TakeAsync(id, ct));

    /// <summary>Closes a Resolved ticket.</summary>
    [HttpPost("{id:int}/close")]
    [Authorize(Roles = "Resident,Admin")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Close(int id, CancellationToken ct) =>
        Ok(await _tickets.CloseAsync(id, ct));

    /// <summary>Lists comments of a ticket in chronological order.</summary>
    [HttpGet("{id:int}/comments")]
    [ProducesResponseType(typeof(List<CommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CommentDto>>> GetComments(int id, CancellationToken ct) =>
        Ok(await _tickets.GetCommentsAsync(id, ct));

    /// <summary>Adds a comment to a ticket that is not Closed.</summary>
    [HttpPost("{id:int}/comments")]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CommentDto>> AddComment(int id, CommentCreateDto dto, CancellationToken ct)
    {
        var comment = await _tickets.AddCommentAsync(id, dto, ct);
        return CreatedAtAction(nameof(GetComments), new { id }, comment);
    }
}
