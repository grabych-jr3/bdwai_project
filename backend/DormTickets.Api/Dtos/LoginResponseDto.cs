namespace DormTickets.Api.Dtos;

public record LoginResponseDto(string Token, DateTime ExpiresAt, UserDto User);
