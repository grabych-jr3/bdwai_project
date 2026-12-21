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
}
