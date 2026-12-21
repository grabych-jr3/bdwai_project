using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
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
                u.Room == null ? null : u.Room.Building.Name + ", pokój " + u.Room.Number))
            .ToListAsync(ct);
    }
}
