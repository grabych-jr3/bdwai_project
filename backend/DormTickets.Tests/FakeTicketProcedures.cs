using DormTickets.Api.Data;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Tests;

/// <summary>Mimics sp_AssignTicket and sp_CloseTicket on the context (stored procedures cannot run in InMemory).</summary>
internal class FakeTicketProcedures : ITicketProcedures
{
    private readonly AppDbContext _db;

    public FakeTicketProcedures(AppDbContext db)
    {
        _db = db;
    }

    public async Task AssignAsync(int ticketId, int? staffId, CancellationToken cancellationToken = default)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException("Ticket not found.");
        if (ticket.Status is not (TicketStatus.New or TicketStatus.Assigned))
            throw new ConflictException("Ticket can be assigned only when its status is New or Assigned.");

        if (staffId.HasValue)
        {
            var isStaff = await _db.Users.AnyAsync(u => u.Id == staffId && u.Role == UserRole.Staff, cancellationToken);
            if (!isStaff)
                throw new BadRequestException("The given user is not a staff member.");
        }
        else
        {
            staffId = await _db.Users
                .Where(u => u.Role == UserRole.Staff)
                .OrderBy(u => _db.Tickets.Count(t => t.AssigneeId == u.Id &&
                    (t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress)))
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new ConflictException("No staff members available.");
        }

        ticket.AssigneeId = staffId;
        ticket.Status = TicketStatus.Assigned;
        ticket.AssignedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task CloseAsync(int ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException("Ticket not found.");
        if (ticket.Status != TicketStatus.Resolved)
            throw new ConflictException("Ticket can be closed only when its status is Resolved.");

        ticket.Status = TicketStatus.Closed;
        ticket.ClosedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }
}
