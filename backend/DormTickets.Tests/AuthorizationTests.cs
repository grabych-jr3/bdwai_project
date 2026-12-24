using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using DormTickets.Api.Controllers;
using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using DormTickets.Api.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DormTickets.Tests;

public class AuthorizationTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();

    public void Dispose() => _db.Dispose();

    private TicketService TicketsFor(ICurrentUser user) =>
        new(_db, new FakeTicketProcedures(_db), user, NullLogger<TicketService>.Instance);

    private AuthService Auth() => new(
        _db,
        new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "DormTickets",
            Audience = "DormTickets.Client",
            Key = "unit-test-signing-key-with-at-least-32-chars!",
            ExpiresMinutes = 60
        })),
        FakeCurrentUser.Admin(),
        NullLogger<AuthService>.Instance);

    private async Task<Ticket> AddTicketAsync(TicketStatus status, int reporterId, int roomId, int? assigneeId = null)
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
    public void CreateEndpoint_IsAllowedForResidentsOnly()
    {
        var attribute = typeof(TicketsController)
            .GetMethod(nameof(TicketsController.Create))!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal("Resident", attribute?.Roles);
    }

    [Fact]
    public async Task GetByIdAsync_ResidentReadingAnotherResidentsTicket_ThrowsForbidden()
    {
        // Ticket of resident 5; resident 6 tries to read it.
        var ticket = await AddTicketAsync(TicketStatus.New, reporterId: 5, roomId: 1);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            TicketsFor(FakeCurrentUser.Resident(6)).GetByIdAsync(ticket.Id));
    }

    [Fact]
    public async Task GetAllAsync_Resident_SeesOnlyOwnTickets()
    {
        await AddTicketAsync(TicketStatus.New, reporterId: 5, roomId: 1);
        await AddTicketAsync(TicketStatus.New, reporterId: 6, roomId: 2);

        var result = await TicketsFor(FakeCurrentUser.Resident(6)).GetAllAsync(new TicketFilter());

        Assert.NotEmpty(result);
        Assert.All(result, t => Assert.Equal("Katarzyna Wójcik", t.ReporterName));
    }

    [Fact]
    public async Task ChangeStatusAsync_StaffNotAssignedToTicket_ThrowsForbidden()
    {
        // Ticket assigned to staff 2; staff 3 tries to start it.
        var ticket = await AddTicketAsync(TicketStatus.Assigned, reporterId: 5, roomId: 1, assigneeId: 2);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            TicketsFor(FakeCurrentUser.Staff(3)).ChangeStatusAsync(ticket.Id, TicketStatus.InProgress));
    }

    [Fact]
    public async Task ChangeStatusAsync_AssignedStaff_CanStartWork()
    {
        var ticket = await AddTicketAsync(TicketStatus.Assigned, reporterId: 5, roomId: 1, assigneeId: 2);

        var result = await TicketsFor(FakeCurrentUser.Staff(2)).ChangeStatusAsync(ticket.Id, TicketStatus.InProgress);

        Assert.Equal(TicketStatus.InProgress, result.Status);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorized()
    {
        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Auth().LoginAsync("anna.kowalska@uken-akademik.pl", "zle-haslo"));

        Assert.Equal("Nieprawidłowy e-mail lub hasło", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsUnauthorizedWithSameMessage()
    {
        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Auth().LoginAsync("nikt@example.com", "Haslo123!"));

        Assert.Equal("Nieprawidłowy e-mail lub hasło", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_WithCorrectPassword_ReturnsTokenWithRoleClaim()
    {
        var result = await Auth().LoginAsync("piotr.nowak@uken-akademik.pl", "Haslo123!");

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Equal("Staff", jwt.Claims.First(c => c.Type == "role").Value);
        Assert.Equal("2", jwt.Subject);
        Assert.Equal(UserRole.Staff, result.User.Role);
    }
}
