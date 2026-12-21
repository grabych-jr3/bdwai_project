using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class TicketService : ITicketService
{
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Assigned] = [TicketStatus.InProgress, TicketStatus.Rejected],
        [TicketStatus.InProgress] = [TicketStatus.Resolved],
        [TicketStatus.New] = [TicketStatus.Rejected]
    };

    private readonly AppDbContext _db;
    private readonly ITicketProcedures _procedures;
    private readonly ILogger<TicketService> _logger;

    public TicketService(AppDbContext db, ITicketProcedures procedures, ILogger<TicketService> logger)
    {
        _db = db;
        _procedures = procedures;
        _logger = logger;
    }

    public async Task<List<TicketListItemDto>> GetAllAsync(TicketFilter filter, CancellationToken ct = default)
    {
        var query = _db.Tickets.AsNoTracking().AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);
        if (filter.Priority.HasValue)
            query = query.Where(t => t.Priority == filter.Priority.Value);
        if (filter.BuildingId.HasValue)
            query = query.Where(t => t.Room.BuildingId == filter.BuildingId.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        if (filter.AssigneeId.HasValue)
            query = query.Where(t => t.AssigneeId == filter.AssigneeId.Value);
        if (filter.ReporterId.HasValue)
            query = query.Where(t => t.ReporterId == filter.ReporterId.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(t => t.Title.Contains(search) || t.Description.Contains(search));
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketListItemDto(
                t.Id,
                t.Title,
                t.Status,
                t.Priority,
                t.Category.Name,
                t.Room.Building.Name,
                t.Room.Number,
                t.Reporter.FirstName + " " + t.Reporter.LastName,
                t.Assignee == null ? null : t.Assignee.FirstName + " " + t.Assignee.LastName,
                t.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<TicketDetailsDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var ticket = await _db.Tickets
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TicketDetailsDto(
                t.Id,
                t.Title,
                t.Description,
                t.Status,
                t.Priority,
                t.CategoryId,
                t.Category.Name,
                t.Room.BuildingId,
                t.Room.Building.Name,
                t.RoomId,
                t.Room.Number,
                t.ReporterId,
                t.Reporter.FirstName + " " + t.Reporter.LastName,
                t.AssigneeId,
                t.Assignee == null ? null : t.Assignee.FirstName + " " + t.Assignee.LastName,
                t.CreatedAt,
                t.AssignedAt,
                t.ResolvedAt,
                t.ClosedAt,
                t.Comments
                    .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
                    .Select(c => new CommentDto(
                        c.Id,
                        c.AuthorId,
                        c.Author.FirstName + " " + c.Author.LastName,
                        c.Author.Role,
                        c.Content,
                        c.CreatedAt))
                    .ToList(),
                t.StatusHistory
                    .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
                    .Select(h => new StatusHistoryDto(h.OldStatus, h.NewStatus, h.ChangedAt))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

        return ticket ?? throw new NotFoundException($"Ticket {id} was not found.");
    }

    public async Task<TicketDetailsDto> CreateAsync(TicketCreateDto dto, CancellationToken ct = default)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct))
            throw new NotFoundException($"Category {dto.CategoryId} was not found.");
        if (!await _db.Rooms.AnyAsync(r => r.Id == dto.RoomId, ct))
            throw new NotFoundException($"Room {dto.RoomId} was not found.");

        var reporter = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == dto.ReporterId, ct)
            ?? throw new NotFoundException($"User {dto.ReporterId} was not found.");
        if (reporter.Role != UserRole.Resident)
            throw new BadRequestException("Only a resident can report a ticket.");

        var ticket = new Ticket
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            CategoryId = dto.CategoryId,
            RoomId = dto.RoomId,
            ReporterId = dto.ReporterId,
            Priority = dto.Priority,
            Status = TicketStatus.New,
            CreatedAt = DateTime.UtcNow
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} created by user {ReporterId}", ticket.Id, ticket.ReporterId);
        return await GetByIdAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailsDto> UpdateAsync(int id, TicketUpdateDto dto, CancellationToken ct = default)
    {
        var ticket = await FindTrackedAsync(id, ct);

        if (ticket.Status is TicketStatus.Closed or TicketStatus.Rejected)
            throw new ConflictException($"A ticket with status {ticket.Status} cannot be edited.");

        if (!await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct))
            throw new NotFoundException($"Category {dto.CategoryId} was not found.");

        ticket.Title = dto.Title.Trim();
        ticket.Description = dto.Description.Trim();
        ticket.CategoryId = dto.CategoryId;
        ticket.Priority = dto.Priority;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} updated", id);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var ticket = await FindTrackedAsync(id, ct);

        if (ticket.Status is not (TicketStatus.New or TicketStatus.Rejected))
            throw new ConflictException("Only tickets with status New or Rejected can be deleted.");

        _db.Tickets.Remove(ticket);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} deleted", id);
    }

    public async Task<TicketDetailsDto> ChangeStatusAsync(int id, TicketStatus newStatus, CancellationToken ct = default)
    {
        if (newStatus == TicketStatus.Assigned)
            throw new ConflictException("Use the assign endpoint (POST /api/tickets/{id}/assign) to assign a ticket.");
        if (newStatus == TicketStatus.Closed)
            throw new ConflictException("Use the close endpoint (POST /api/tickets/{id}/close) to close a ticket.");

        var ticket = await FindTrackedAsync(id, ct);
        var oldStatus = ticket.Status;

        if (!AllowedTransitions.TryGetValue(oldStatus, out var allowed) || !allowed.Contains(newStatus))
            throw new ConflictException($"Transition from {oldStatus} to {newStatus} is not allowed.");

        ticket.Status = newStatus;
        if (newStatus == TicketStatus.Resolved)
            ticket.ResolvedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} status changed from {OldStatus} to {NewStatus}", id, oldStatus, newStatus);
        return await GetByIdAsync(id, ct);
    }

    public async Task<TicketDetailsDto> AssignAsync(int id, int? staffId, CancellationToken ct = default)
    {
        await _procedures.AssignAsync(id, staffId, ct);

        _logger.LogInformation("Ticket {TicketId} assigned (requested staff: {StaffId})", id, staffId);
        return await GetByIdAsync(id, ct);
    }

    public async Task<TicketDetailsDto> CloseAsync(int id, CancellationToken ct = default)
    {
        await _procedures.CloseAsync(id, ct);

        _logger.LogInformation("Ticket {TicketId} closed", id);
        return await GetByIdAsync(id, ct);
    }

    public async Task<List<CommentDto>> GetCommentsAsync(int ticketId, CancellationToken ct = default)
    {
        if (!await _db.Tickets.AnyAsync(t => t.Id == ticketId, ct))
            throw new NotFoundException($"Ticket {ticketId} was not found.");

        return await _db.TicketComments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new CommentDto(
                c.Id,
                c.AuthorId,
                c.Author.FirstName + " " + c.Author.LastName,
                c.Author.Role,
                c.Content,
                c.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<CommentDto> AddCommentAsync(int ticketId, CommentCreateDto dto, CancellationToken ct = default)
    {
        var ticket = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException($"Ticket {ticketId} was not found.");
        var author = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == dto.AuthorId, ct)
            ?? throw new NotFoundException($"User {dto.AuthorId} was not found.");

        if (ticket.Status == TicketStatus.Closed)
            throw new ConflictException("A closed ticket cannot be commented on.");

        var comment = new TicketComment
        {
            TicketId = ticketId,
            AuthorId = author.Id,
            Content = dto.Content.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.TicketComments.Add(comment);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Comment {CommentId} added to ticket {TicketId}", comment.Id, ticketId);
        return new CommentDto(
            comment.Id,
            author.Id,
            author.FirstName + " " + author.LastName,
            author.Role,
            comment.Content,
            comment.CreatedAt);
    }

    private async Task<Ticket> FindTrackedAsync(int id, CancellationToken ct) =>
        await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new NotFoundException($"Ticket {id} was not found.");
}
