using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services.Auth;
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
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<TicketService> _logger;

    public TicketService(AppDbContext db, ITicketProcedures procedures, ICurrentUser currentUser, ILogger<TicketService> logger)
    {
        _db = db;
        _procedures = procedures;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<List<TicketListItemDto>> GetAllAsync(TicketFilter filter, CancellationToken ct = default)
    {
        if (filter.Status.HasValue)
            InputGuard.RequireDefined(filter.Status.Value, "Status");
        if (filter.Priority.HasValue)
            InputGuard.RequireDefined(filter.Priority.Value, "Priorytet");

        var query = _db.Tickets.AsNoTracking().AsQueryable();

        // Ownership: a resident sees only own tickets, staff only assigned ones, admin everything.
        var userId = _currentUser.UserId;
        if (_currentUser.IsInRole(UserRole.Resident))
            query = query.Where(t => t.ReporterId == userId);
        else if (_currentUser.IsInRole(UserRole.Staff))
            query = query.Where(t => t.AssigneeId == userId);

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
        var access = await GetAccessInfoAsync(id, ct);
        EnsureCanView(access);
        return await LoadDetailsAsync(id, ct);
    }

    public async Task<TicketDetailsDto> CreateAsync(TicketCreateDto dto, CancellationToken ct = default)
    {
        int reporterId;
        if (_currentUser.IsInRole(UserRole.Resident))
        {
            if (dto.ReporterId.HasValue && dto.ReporterId.Value != _currentUser.UserId)
                throw new ForbiddenException("Mieszkaniec może zgłaszać awarie tylko we własnym imieniu.");
            reporterId = _currentUser.UserId;
        }
        else if (_currentUser.IsInRole(UserRole.Admin))
        {
            reporterId = dto.ReporterId
                ?? throw new BadRequestException("Administrator musi wskazać mieszkańca (ReporterId), w imieniu którego tworzy zgłoszenie.");
        }
        else
        {
            throw new ForbiddenException("Tylko mieszkaniec lub administrator może tworzyć zgłoszenia.");
        }

        InputGuard.RequireDefined(dto.Priority, "Priorytet");
        var title = InputGuard.RequireText(dto.Title, "Tytuł", 5, 150);
        var description = InputGuard.RequireText(dto.Description, "Opis", 10, 2000);

        if (!await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct))
            throw new NotFoundException($"Nie znaleziono kategorii o id {dto.CategoryId}.");

        var reporter = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == reporterId, ct)
            ?? throw new NotFoundException($"Nie znaleziono użytkownika o id {reporterId}.");
        if (reporter.Role != UserRole.Resident)
            throw new BadRequestException("Zgłoszenie może utworzyć tylko mieszkaniec.");
        if (reporter.RoomId is null)
            throw new BadRequestException("Mieszkaniec nie ma przypisanego pokoju.");

        var ticket = new Ticket
        {
            Title = title,
            Description = description,
            CategoryId = dto.CategoryId,
            RoomId = reporter.RoomId.Value,
            ReporterId = reporter.Id,
            Priority = dto.Priority,
            Status = TicketStatus.New,
            CreatedAt = DateTime.UtcNow
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} created by user {UserId} for reporter {ReporterId}",
            ticket.Id, _currentUser.UserId, ticket.ReporterId);
        return await LoadDetailsAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailsDto> UpdateAsync(int id, TicketUpdateDto dto, CancellationToken ct = default)
    {
        var ticket = await FindTrackedAsync(id, ct);

        if (_currentUser.IsInRole(UserRole.Resident))
        {
            if (ticket.ReporterId != _currentUser.UserId)
                throw new ForbiddenException("Nie masz dostępu do tego zgłoszenia.");
            if (ticket.Status != TicketStatus.New)
                throw new ConflictException("Mieszkaniec może edytować zgłoszenie tylko w statusie New.");
        }
        else if (_currentUser.IsInRole(UserRole.Admin))
        {
            if (ticket.Status is TicketStatus.Closed or TicketStatus.Rejected)
                throw new ConflictException($"Zgłoszenia ze statusem {ticket.Status} nie można edytować.");
        }
        else
        {
            throw new ForbiddenException("Nie masz uprawnień do edycji zgłoszeń.");
        }

        InputGuard.RequireDefined(dto.Priority, "Priorytet");
        var title = InputGuard.RequireText(dto.Title, "Tytuł", 5, 150);
        var description = InputGuard.RequireText(dto.Description, "Opis", 10, 2000);

        if (!await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId, ct))
            throw new NotFoundException($"Nie znaleziono kategorii o id {dto.CategoryId}.");

        ticket.Title = title;
        ticket.Description = description;
        ticket.CategoryId = dto.CategoryId;
        ticket.Priority = dto.Priority;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} updated by user {UserId}", id, _currentUser.UserId);
        return await LoadDetailsAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        RequireAdmin("Tylko administrator może usuwać zgłoszenia.");
        var ticket = await FindTrackedAsync(id, ct);

        if (ticket.Status is not (TicketStatus.New or TicketStatus.Rejected))
            throw new ConflictException("Usunąć można tylko zgłoszenia ze statusem New lub Rejected.");

        _db.Tickets.Remove(ticket);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} deleted by user {UserId}", id, _currentUser.UserId);
    }

    public async Task<TicketDetailsDto> ChangeStatusAsync(int id, TicketStatus newStatus, CancellationToken ct = default)
    {
        InputGuard.RequireDefined(newStatus, "Status");
        if (newStatus == TicketStatus.Assigned)
            throw new ConflictException("Do przypisania zgłoszenia użyj endpointu POST /api/tickets/{id}/assign.");
        if (newStatus == TicketStatus.Closed)
            throw new ConflictException("Do zamknięcia zgłoszenia użyj endpointu POST /api/tickets/{id}/close.");

        var ticket = await FindTrackedAsync(id, ct);
        var oldStatus = ticket.Status;

        if (newStatus == TicketStatus.Rejected)
        {
            RequireAdmin("Tylko administrator może odrzucić zgłoszenie.");
        }
        else if (!_currentUser.IsInRole(UserRole.Admin))
        {
            // InProgress / Resolved: only the staff member the ticket is assigned to.
            if (!_currentUser.IsInRole(UserRole.Staff) || ticket.AssigneeId != _currentUser.UserId)
                throw new ForbiddenException("Status może zmienić tylko pracownik, do którego przypisano zgłoszenie.");
        }

        if (!AllowedTransitions.TryGetValue(oldStatus, out var allowed) || !allowed.Contains(newStatus))
            throw new ConflictException($"Zmiana statusu z {oldStatus} na {newStatus} jest niedozwolona.");

        ticket.Status = newStatus;
        if (newStatus == TicketStatus.Resolved)
            ticket.ResolvedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} status changed from {OldStatus} to {NewStatus} by user {UserId}",
            id, oldStatus, newStatus, _currentUser.UserId);
        return await LoadDetailsAsync(id, ct);
    }

    public async Task<TicketDetailsDto> AssignAsync(int id, int? staffId, CancellationToken ct = default)
    {
        RequireAdmin("Tylko administrator może przypisywać zgłoszenia.");

        if (!await _db.Tickets.AnyAsync(t => t.Id == id, ct))
            throw new NotFoundException($"Nie znaleziono zgłoszenia o id {id}.");
        if (staffId.HasValue && !await _db.Users.AnyAsync(u => u.Id == staffId.Value && u.Role == UserRole.Staff, ct))
            throw new BadRequestException("Wskazany użytkownik nie istnieje lub nie jest pracownikiem obsługi.");

        await _procedures.AssignAsync(id, staffId, ct);

        _logger.LogInformation("Ticket {TicketId} assigned by user {UserId} (requested staff: {StaffId})",
            id, _currentUser.UserId, staffId);
        return await LoadDetailsAsync(id, ct);
    }

    public async Task<TicketDetailsDto> CloseAsync(int id, CancellationToken ct = default)
    {
        var access = await GetAccessInfoAsync(id, ct);
        var isReporter = _currentUser.IsInRole(UserRole.Resident) && access.ReporterId == _currentUser.UserId;
        if (!_currentUser.IsInRole(UserRole.Admin) && !isReporter)
            throw new ForbiddenException("Zgłoszenie może zamknąć tylko administrator lub mieszkaniec, który je zgłosił.");

        await _procedures.CloseAsync(id, ct);

        _logger.LogInformation("Ticket {TicketId} closed by user {UserId}", id, _currentUser.UserId);
        return await LoadDetailsAsync(id, ct);
    }

    public async Task<List<CommentDto>> GetCommentsAsync(int ticketId, CancellationToken ct = default)
    {
        EnsureCanView(await GetAccessInfoAsync(ticketId, ct));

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
        var access = await GetAccessInfoAsync(ticketId, ct);
        EnsureCanView(access);

        var content = InputGuard.RequireText(dto.Content, "Treść komentarza", 1, 1000);
        var authorId = _currentUser.UserId;
        var author = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == authorId, ct)
            ?? throw new NotFoundException($"Nie znaleziono użytkownika o id {authorId}.");

        if (access.Status == TicketStatus.Closed)
            throw new ConflictException("Zamknięte zgłoszenie nie może być komentowane.");

        var comment = new TicketComment
        {
            TicketId = ticketId,
            AuthorId = author.Id,
            Content = content,
            CreatedAt = DateTime.UtcNow
        };

        _db.TicketComments.Add(comment);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Comment {CommentId} added to ticket {TicketId} by user {UserId}",
            comment.Id, ticketId, author.Id);
        return new CommentDto(
            comment.Id,
            author.Id,
            author.FirstName + " " + author.LastName,
            author.Role,
            comment.Content,
            comment.CreatedAt);
    }

    private sealed record AccessInfo(int ReporterId, int? AssigneeId, TicketStatus Status);

    private async Task<AccessInfo> GetAccessInfoAsync(int id, CancellationToken ct) =>
        await _db.Tickets
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new AccessInfo(t.ReporterId, t.AssigneeId, t.Status))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Nie znaleziono zgłoszenia o id {id}.");

    private void EnsureCanView(AccessInfo ticket)
    {
        var userId = _currentUser.UserId;
        var allowed = _currentUser.Role switch
        {
            UserRole.Admin => true,
            UserRole.Resident => ticket.ReporterId == userId,
            UserRole.Staff => ticket.AssigneeId == userId,
            _ => false
        };

        if (!allowed)
            throw new ForbiddenException("Nie masz dostępu do tego zgłoszenia.");
    }

    private void RequireAdmin(string message)
    {
        if (!_currentUser.IsInRole(UserRole.Admin))
            throw new ForbiddenException(message);
    }

    private async Task<TicketDetailsDto> LoadDetailsAsync(int id, CancellationToken ct)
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

        return ticket ?? throw new NotFoundException($"Nie znaleziono zgłoszenia o id {id}.");
    }

    private async Task<Ticket> FindTrackedAsync(int id, CancellationToken ct) =>
        await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new NotFoundException($"Nie znaleziono zgłoszenia o id {id}.");
}
