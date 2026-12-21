using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public record TicketDetailsDto(
    int Id,
    string Title,
    string Description,
    TicketStatus Status,
    TicketPriority Priority,
    int CategoryId,
    string CategoryName,
    int BuildingId,
    string BuildingName,
    int RoomId,
    string RoomNumber,
    int ReporterId,
    string ReporterName,
    int? AssigneeId,
    string? AssigneeName,
    DateTime CreatedAt,
    DateTime? AssignedAt,
    DateTime? ResolvedAt,
    DateTime? ClosedAt,
    List<CommentDto> Comments,
    List<StatusHistoryDto> StatusHistory);
