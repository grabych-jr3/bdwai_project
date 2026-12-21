using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class BuildingService : IBuildingService
{
    private readonly AppDbContext _db;
    private readonly ILogger<BuildingService> _logger;

    public BuildingService(AppDbContext db, ILogger<BuildingService> logger)
    {
        _db = db;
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
        var name = dto.Name.Trim();
        if (await _db.Buildings.AnyAsync(b => b.Name == name, ct))
            throw new ConflictException($"A building named '{name}' already exists.");

        var building = new Building { Name = name, Address = dto.Address.Trim() };
        _db.Buildings.Add(building);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Building {BuildingId} created", building.Id);
        return new BuildingDto(building.Id, building.Name, building.Address, []);
    }
}
