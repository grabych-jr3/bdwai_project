using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using DormTickets.Api.Services.Auth;
using Microsoft.Extensions.Logging.Abstractions;

namespace DormTickets.Tests;

public class StaffTakeTicketTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();

    public void Dispose() => _db.Dispose();

    private TicketService ServiceFor(ICurrentUser user) =>
        new(_db, new FakeTicketProcedures(_db), user, NullLogger<TicketService>.Instance);

    private async Task<Ticket> AddTicketAsync(TicketStatus status, int? assigneeId = null)
    {
        var ticket = new Ticket
        {
            Title = "Testowe zgłoszenie",
            Description = "Opis testowego zgłoszenia.",
            CategoryId = 1,
            RoomId = 1,
            ReporterId = 5,
            AssigneeId = assigneeId,
            Priority = TicketPriority.Low,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        return ticket;
    }

    [Fact]
    public async Task TakeAsync_NewTicket_AssignsItToCurrentStaff()
    {
        var ticket = await AddTicketAsync(TicketStatus.New);

        var result = await ServiceFor(FakeCurrentUser.Staff(3)).TakeAsync(ticket.Id);

        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(3, result.AssigneeId);
        Assert.NotNull(result.AssignedAt);
    }

    [Fact]
    public async Task TakeAsync_AlreadyAssignedTicket_ThrowsConflict()
    {
        var ticket = await AddTicketAsync(TicketStatus.Assigned, assigneeId: 2);

        await Assert.ThrowsAsync<ConflictException>(() => ServiceFor(FakeCurrentUser.Staff(3)).TakeAsync(ticket.Id));
    }

    [Fact]
    public async Task TakeAsync_ByResident_ThrowsForbidden()
    {
        var ticket = await AddTicketAsync(TicketStatus.New);

        await Assert.ThrowsAsync<ForbiddenException>(() => ServiceFor(FakeCurrentUser.Resident()).TakeAsync(ticket.Id));
    }

    [Fact]
    public async Task TakeAsync_MissingTicket_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(FakeCurrentUser.Staff()).TakeAsync(999));

    [Fact]
    public async Task GetByIdAsync_StaffCanViewAvailableNewTicket()
    {
        var ticket = await AddTicketAsync(TicketStatus.New);

        var result = await ServiceFor(FakeCurrentUser.Staff(3)).GetByIdAsync(ticket.Id);

        Assert.Equal(ticket.Id, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_StaffCannotViewTicketAssignedToAnotherStaff()
    {
        var ticket = await AddTicketAsync(TicketStatus.Assigned, assigneeId: 2);

        await Assert.ThrowsAsync<ForbiddenException>(() => ServiceFor(FakeCurrentUser.Staff(3)).GetByIdAsync(ticket.Id));
    }

    [Fact]
    public async Task AddCommentAsync_StaffOnAvailableTicket_ThrowsForbiddenUntilTaken()
    {
        var ticket = await AddTicketAsync(TicketStatus.New);
        var staff = ServiceFor(FakeCurrentUser.Staff(3));

        await Assert.ThrowsAsync<ForbiddenException>(() => staff.AddCommentAsync(ticket.Id, new CommentCreateDto("Zajmę się tym.")));

        await staff.TakeAsync(ticket.Id);
        var comment = await staff.AddCommentAsync(ticket.Id, new CommentCreateDto("Zajmę się tym."));
        Assert.Equal(3, comment.AuthorId);
    }

    [Fact]
    public async Task GetAllAsync_StaffDefaultScope_ReturnsOnlyOwnTickets()
    {
        var mine = await AddTicketAsync(TicketStatus.Assigned, assigneeId: 3);
        await AddTicketAsync(TicketStatus.Assigned, assigneeId: 2);
        await AddTicketAsync(TicketStatus.New);

        var result = await ServiceFor(FakeCurrentUser.Staff(3)).GetAllAsync(new TicketFilter());

        Assert.Contains(result, t => t.Id == mine.Id);
        Assert.All(result, t => Assert.Equal("Marek Wiśniewski", t.AssigneeName));
    }

    [Fact]
    public async Task GetAllAsync_StaffAvailableScope_ReturnsOnlyNewUnassigned()
    {
        var free = await AddTicketAsync(TicketStatus.New);
        await AddTicketAsync(TicketStatus.Assigned, assigneeId: 3);

        var result = await ServiceFor(FakeCurrentUser.Staff(3))
            .GetAllAsync(new TicketFilter { Scope = TicketScope.Available });

        Assert.Contains(result, t => t.Id == free.Id);
        Assert.All(result, t =>
        {
            Assert.Equal(TicketStatus.New, t.Status);
            Assert.Null(t.AssigneeName);
        });
    }

    [Fact]
    public async Task AssignAsync_AdminReassignsAssignedTicket()
    {
        var ticket = await AddTicketAsync(TicketStatus.Assigned, assigneeId: 2);

        var result = await ServiceFor(FakeCurrentUser.Admin()).AssignAsync(ticket.Id, 4);

        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(4, result.AssigneeId);
    }

    [Fact]
    public async Task AssignAsync_InProgressTicket_ThrowsConflict()
    {
        var ticket = await AddTicketAsync(TicketStatus.InProgress, assigneeId: 2);

        await Assert.ThrowsAsync<ConflictException>(() => ServiceFor(FakeCurrentUser.Admin()).AssignAsync(ticket.Id, 4));
    }
}
