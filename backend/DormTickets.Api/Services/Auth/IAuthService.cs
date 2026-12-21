using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services.Auth;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(string email, string password, CancellationToken ct = default);

    /// <summary>Creates a not yet approved resident account.</summary>
    Task<RegisterResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default);

    Task<UserDto> GetCurrentAsync(CancellationToken ct = default);
}
