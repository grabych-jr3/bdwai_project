using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    private readonly ICurrentUser _currentUser;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext db, ICurrentUser currentUser, ILogger<UserService> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<List<UserDto>> GetAllAsync(UserRole? role, CancellationToken ct = default)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();
        if (role.HasValue)
        {
            InputGuard.RequireDefined(role.Value, "Rola");
            query = query.Where(u => u.Role == role.Value);
        }

        return await query
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Select(u => new UserDto(
                u.Id,
                u.FirstName + " " + u.LastName,
                u.Email,
                u.Role,
                u.RoomId,
                u.Room == null ? null : u.Room.Building.Name + ", pokój " + u.Room.Number,
                u.IsApproved))
            .ToListAsync(ct);
    }

    public async Task<List<UserDto>> GetPendingAsync(CancellationToken ct = default) =>
        await _db.Users
            .AsNoTracking()
            .Where(u => !u.IsApproved)
            .OrderBy(u => u.Id)
            .Select(u => new UserDto(
                u.Id,
                u.FirstName + " " + u.LastName,
                u.Email,
                u.Role,
                u.RoomId,
                u.Room == null ? null : u.Room.Building.Name + ", pokój " + u.Room.Number,
                u.IsApproved))
            .ToListAsync(ct);

    public async Task ApproveAsync(int id, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException($"Nie znaleziono użytkownika o id {id}.");
        if (user.IsApproved)
            return;

        user.IsApproved = true;
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("User {UserId} approved by user {AdminId}", id, _currentUser.UserId);
    }

    public async Task RejectAsync(int id, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new NotFoundException($"Nie znaleziono użytkownika o id {id}.");
        if (user.IsApproved)
            throw new ConflictException("Nie można odrzucić konta, które zostało już zatwierdzone.");

        _db.Users.Remove(user);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Registration of user {UserId} rejected by user {AdminId}", id, _currentUser.UserId);
    }
}
