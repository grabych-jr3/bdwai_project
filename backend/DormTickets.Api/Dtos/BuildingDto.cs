namespace DormTickets.Api.Dtos;

public record BuildingDto(int Id, string Name, string Address, List<RoomDto> Rooms);
