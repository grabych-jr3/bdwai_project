using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class BuildingService : IBuildingService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<BuildingService> _logger;

    public BuildingService(AppDbContext db, ICurrentUser currentUser, ILogger<BuildingService> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<List<BuildingDto>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Buildings
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BuildingDto(
                b.Id,
                b.Name,
                b.Address,
                b.Rooms
                    .OrderBy(r => r.Floor).ThenBy(r => r.Number)
                    .Select(r => new RoomDto(r.Id, r.BuildingId, r.Number, r.Floor))
                    .ToList()))
            .ToListAsync(ct);

    public async Task<BuildingDto> CreateAsync(BuildingCreateDto dto, CancellationToken ct = default)
    {
        var name = InputGuard.RequireText(dto.Name, "Nazwa budynku", 2, 100);
        var address = InputGuard.RequireText(dto.Address, "Adres", 5, 200);
        var lowered = name.ToLower();
        if (await _db.Buildings.AnyAsync(b => b.Name.ToLower() == lowered, ct))
            throw new ConflictException($"Budynek o nazwie „{name}” już istnieje.");

        var building = new Building { Name = name, Address = address };
        _db.Buildings.Add(building);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Building {BuildingId} created by user {UserId}", building.Id, _currentUser.UserId);
        return new BuildingDto(building.Id, building.Name, building.Address, []);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var building = await _db.Buildings.Include(b => b.Rooms).FirstOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new NotFoundException($"Nie znaleziono budynku o id {id}.");

        var inUse = await _db.Rooms.AnyAsync(
            r => r.BuildingId == id && (r.Residents.Any() || r.Tickets.Any()), ct);
        if (inUse)
            throw new ConflictException("Nie można usunąć budynku, w którym są mieszkańcy lub zgłoszenia.");

        // Rooms and the building are removed by a single SaveChanges, i.e. in one database transaction.
        _db.Rooms.RemoveRange(building.Rooms);
        _db.Buildings.Remove(building);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Building {BuildingId} deleted with {RoomCount} rooms by user {UserId}",
            id, building.Rooms.Count, _currentUser.UserId);
    }

    public async Task<RoomDto> AddRoomAsync(int buildingId, RoomCreateDto dto, CancellationToken ct = default)
    {
        if (!await _db.Buildings.AnyAsync(b => b.Id == buildingId, ct))
            throw new NotFoundException($"Nie znaleziono budynku o id {buildingId}.");

        var number = InputGuard.RequireText(dto.Number, "Numer pokoju", 1, 10);
        if (dto.Floor is < 0 or > 30)
            throw new BadRequestException("Piętro musi mieścić się w przedziale 0–30.");

        var lowered = number.ToLower();
        if (await _db.Rooms.AnyAsync(r => r.BuildingId == buildingId && r.Number.ToLower() == lowered, ct))
            throw new ConflictException($"Pokój o numerze {number} już istnieje w tym budynku.");

        var room = new Room { BuildingId = buildingId, Number = number, Floor = dto.Floor };
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Room {RoomId} ({RoomNumber}) added to building {BuildingId} by user {UserId}",
            room.Id, room.Number, buildingId, _currentUser.UserId);
        return new RoomDto(room.Id, room.BuildingId, room.Number, room.Floor);
    }

    public async Task DeleteRoomAsync(int roomId, CancellationToken ct = default)
    {
        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == roomId, ct)
            ?? throw new NotFoundException($"Nie znaleziono pokoju o id {roomId}.");

        if (await _db.Users.AnyAsync(u => u.RoomId == roomId, ct) || await _db.Tickets.AnyAsync(t => t.RoomId == roomId, ct))
            throw new ConflictException("Nie można usunąć pokoju, w którym są mieszkańcy lub zgłoszenia.");

        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Room {RoomId} deleted by user {UserId}", roomId, _currentUser.UserId);
    }
}
