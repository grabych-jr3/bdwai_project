using DormTickets.Api.Entities;

namespace DormTickets.Api.Services.Auth;

public interface IJwtTokenService
{
    /// <summary>Creates a signed JWT for the user (claims: sub, email, name, role).</summary>
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
