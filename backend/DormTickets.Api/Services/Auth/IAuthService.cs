using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services.Auth;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(string email, string password, CancellationToken ct = default);

    Task<UserDto> GetCurrentAsync(CancellationToken ct = default);
}
