using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public record TicketListItemDto(
    int Id,
    string Title,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string BuildingName,
    string RoomNumber,
    string ReporterName,
    string? AssigneeName,
    DateTime CreatedAt);
