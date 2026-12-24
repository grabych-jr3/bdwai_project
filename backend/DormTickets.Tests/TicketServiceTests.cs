using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using DormTickets.Api.Services.Auth;
using Microsoft.Extensions.Logging.Abstractions;

namespace DormTickets.Tests;

public class TicketServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly TicketService _service;

    public TicketServiceTests()
    {
        _service = ServiceFor(FakeCurrentUser.Admin());
    }

    private TicketService ServiceFor(ICurrentUser user) =>
        new(_db, new FakeTicketProcedures(_db), user, NullLogger<TicketService>.Instance);

    public void Dispose() => _db.Dispose();

    private static TicketCreateDto NewTicket(int categoryId = 1) =>
        new("Cieknący kran", "Kran w łazience cieknie od tygodnia.", categoryId, TicketPriority.Medium);

    private async Task<Ticket> AddTicketAsync(TicketStatus status, int roomId = 1, int reporterId = 5, int? assigneeId = null)
    {
        var ticket = new Ticket
        {
            Title = "Testowe zgłoszenie",
            Description = "Opis testowego zgłoszenia.",
            CategoryId = 1,
            RoomId = roomId,
            ReporterId = reporterId,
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
    public async Task CreateAsync_WithValidData_CreatesTicketWithStatusNew()
    {
        var result = await ServiceFor(FakeCurrentUser.Resident()).CreateAsync(NewTicket());

        Assert.Equal(TicketStatus.New, result.Status);
        Assert.Equal("Cieknący kran", result.Title);
        Assert.NotNull(await _db.Tickets.FindAsync(result.Id));
    }

    [Fact]
    public async Task CreateAsync_WithNonExistingCategory_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(FakeCurrentUser.Resident()).CreateAsync(NewTicket(categoryId: 999)));
    }

    [Fact]
    public async Task CreateAsync_AsAdmin_ThrowsForbidden()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => _service.CreateAsync(NewTicket()));
    }

    [Fact]
    public async Task CreateAsync_AsResident_UsesOwnRoomAndReporter()
    {
        // Resident 7 lives in room 3 (seed data).
        var result = await ServiceFor(FakeCurrentUser.Resident(7)).CreateAsync(NewTicket());

        Assert.Equal(7, result.ReporterId);
        Assert.Equal(3, result.RoomId);
    }

    [Fact]
    public async Task ChangeStatusAsync_InProgressToResolved_SetsResolvedAt()
    {
        var ticket = await AddTicketAsync(TicketStatus.InProgress);

        var result = await _service.ChangeStatusAsync(ticket.Id, TicketStatus.Resolved);

        Assert.Equal(TicketStatus.Resolved, result.Status);
        Assert.NotNull(result.ResolvedAt);
    }

    [Fact]
    public async Task ChangeStatusAsync_ResolveByAssignee_SetsResolvedAt()
    {
        var ticket = await AddTicketAsync(TicketStatus.InProgress, assigneeId: 2);

        var result = await ServiceFor(FakeCurrentUser.Staff(2)).ChangeStatusAsync(ticket.Id, TicketStatus.Resolved);

        Assert.Equal(TicketStatus.Resolved, result.Status);
        Assert.NotNull(result.ResolvedAt);
    }

    [Fact]
    public async Task ChangeStatusAsync_ResolveByOtherStaff_ThrowsForbidden()
    {
        var ticket = await AddTicketAsync(TicketStatus.InProgress, assigneeId: 2);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ServiceFor(FakeCurrentUser.Staff(3)).ChangeStatusAsync(ticket.Id, TicketStatus.Resolved));
    }

    [Fact]
    public async Task ChangeStatusAsync_ResolveWhenNotInProgress_ThrowsConflict()
    {
        var ticket = await AddTicketAsync(TicketStatus.Assigned, assigneeId: 2);

        await Assert.ThrowsAsync<ConflictException>(() =>
            ServiceFor(FakeCurrentUser.Staff(2)).ChangeStatusAsync(ticket.Id, TicketStatus.Resolved));
    }

    [Fact]
    public async Task UpdateAsync_ResolvedTicket_ThrowsConflict()
    {
        var ticket = await AddTicketAsync(TicketStatus.Resolved);
        var dto = new TicketUpdateDto("Nowy tytuł", "Nowy opis testowego zgłoszenia.", 1, TicketPriority.Low);

        await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(ticket.Id, dto));
    }

    [Fact]
    public async Task AddCommentAsync_OnResolvedTicket_ThrowsConflict()
    {
        var ticket = await AddTicketAsync(TicketStatus.Resolved);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.AddCommentAsync(ticket.Id, new CommentCreateDto("Komentarz")));
    }

    [Fact]
    public async Task GetAllAsync_FiltersByStatusAndBuilding()
    {
        // Room 1 is in building 1, room 4 in building 2 (seed data).
        var inB1 = await AddTicketAsync(TicketStatus.Rejected, roomId: 1, reporterId: 5);
        await AddTicketAsync(TicketStatus.Rejected, roomId: 4, reporterId: 8);
        await AddTicketAsync(TicketStatus.Resolved, roomId: 1, reporterId: 5);

        var result = await _service.GetAllAsync(new TicketFilter { Status = TicketStatus.Rejected, BuildingId = 1 });

        Assert.Contains(result, t => t.Id == inB1.Id);
        Assert.All(result, t =>
        {
            Assert.Equal(TicketStatus.Rejected, t.Status);
            Assert.Equal("Akademik Żaczek", t.BuildingName);
        });
    }

    [Fact]
    public async Task AddCommentAsync_ToNonExistingTicket_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.AddCommentAsync(9999, new CommentCreateDto("Komentarz")));
    }

    [Fact]
    public async Task DeleteAsync_OfInProgressTicket_ThrowsConflict()
    {
        var ticket = await AddTicketAsync(TicketStatus.InProgress);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(ticket.Id));
    }

    [Fact]
    public async Task AssignAsync_WithoutStaff_AssignsStaffMemberAndSetsStatusAssigned()
    {
        var ticket = await AddTicketAsync(TicketStatus.New);

        var result = await _service.AssignAsync(ticket.Id, null);

        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.NotNull(result.AssigneeId);
        Assert.NotNull(result.AssignedAt);
    }
}
