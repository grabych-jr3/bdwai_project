using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services;

public interface IBuildingService
{
    Task<List<BuildingDto>> GetAllAsync(CancellationToken ct = default);
    Task<BuildingDto> CreateAsync(BuildingCreateDto dto, CancellationToken ct = default);

    /// <summary>Deletes a building together with its rooms; refused when any room has residents or tickets.</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);

    Task<RoomDto> AddRoomAsync(int buildingId, RoomCreateDto dto, CancellationToken ct = default);

    /// <summary>Deletes a room; refused when it has residents or tickets.</summary>
    Task DeleteRoomAsync(int roomId, CancellationToken ct = default);
}
