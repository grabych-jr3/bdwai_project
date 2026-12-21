namespace DormTickets.Api.Dtos;

public record StatusHistoryDto(string? OldStatus, string NewStatus, DateTime ChangedAt);
