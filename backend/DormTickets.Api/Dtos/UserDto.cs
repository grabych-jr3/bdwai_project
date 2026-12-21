using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public record UserDto(int Id, string FullName, string Email, UserRole Role, int? RoomId, string? RoomLabel, bool IsApproved = true);
