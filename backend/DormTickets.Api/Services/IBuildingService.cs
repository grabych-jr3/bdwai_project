using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services;

public interface IBuildingService
{
    Task<List<BuildingDto>> GetAllAsync(CancellationToken ct = default);
    Task<BuildingDto> CreateAsync(BuildingCreateDto dto, CancellationToken ct = default);
}
