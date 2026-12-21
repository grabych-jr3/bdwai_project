using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DormTickets.Tests;

public class BuildingManagementTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();

    public void Dispose() => _db.Dispose();

    private BuildingService Service() =>
        new(_db, FakeCurrentUser.Admin(), NullLogger<BuildingService>.Instance);

    private async Task<Building> AddEmptyBuildingAsync(params string[] roomNumbers)
    {
        var building = new Building { Name = "Pusty budynek", Address = "ul. Testowa 1, Kraków" };
        foreach (var number in roomNumbers)
            building.Rooms.Add(new Room { Number = number, Floor = 1 });
        _db.Buildings.Add(building);
        await _db.SaveChangesAsync();
        return building;
    }

    [Fact]
    public async Task DeleteAsync_BuildingWithResidents_ThrowsConflict()
    {
        // Seeded building 1 has residents and tickets.
        await Assert.ThrowsAsync<ConflictException>(() => Service().DeleteAsync(1));
        Assert.True(await _db.Buildings.AnyAsync(b => b.Id == 1));
    }

    [Fact]
    public async Task DeleteAsync_EmptyBuilding_RemovesBuildingAndItsRooms()
    {
        var building = await AddEmptyBuildingAsync("1", "2");

        await Service().DeleteAsync(building.Id);

        Assert.False(await _db.Buildings.AnyAsync(b => b.Id == building.Id));
        Assert.False(await _db.Rooms.AnyAsync(r => r.BuildingId == building.Id));
    }

    [Fact]
    public async Task DeleteAsync_MissingBuilding_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => Service().DeleteAsync(999));

    [Fact]
    public async Task AddRoomAsync_DuplicateNumberInBuilding_ThrowsConflict()
    {
        // Room "101" already exists in seeded building 1.
        await Assert.ThrowsAsync<ConflictException>(() => Service().AddRoomAsync(1, new RoomCreateDto("101", 1)));
    }

    [Fact]
    public async Task AddRoomAsync_SameNumberInAnotherBuilding_IsAllowed()
    {
        var room = await Service().AddRoomAsync(2, new RoomCreateDto("101", 1));

        Assert.Equal(2, room.BuildingId);
        Assert.Equal("101", room.Number);
    }

    [Fact]
    public async Task AddRoomAsync_FloorOutOfRange_ThrowsBadRequest() =>
        await Assert.ThrowsAsync<BadRequestException>(() => Service().AddRoomAsync(1, new RoomCreateDto("999", 31)));

    [Fact]
    public async Task DeleteRoomAsync_RoomWithTickets_ThrowsConflict()
    {
        // Seeded room 5 has a ticket but no residents.
        await Assert.ThrowsAsync<ConflictException>(() => Service().DeleteRoomAsync(5));
    }

    [Fact]
    public async Task DeleteRoomAsync_EmptyRoom_IsRemoved()
    {
        var room = await Service().AddRoomAsync(1, new RoomCreateDto("777", 7));

        await Service().DeleteRoomAsync(room.Id);

        Assert.False(await _db.Rooms.AnyAsync(r => r.Id == room.Id));
    }
}
