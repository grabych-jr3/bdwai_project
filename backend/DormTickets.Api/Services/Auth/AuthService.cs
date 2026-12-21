using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services.Auth;

public class AuthService : IAuthService
{
    private const string InvalidCredentials = "Nieprawidłowy e-mail lub hasło";

    private readonly AppDbContext _db;
    private readonly IJwtTokenService _tokens;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthService(AppDbContext db, IJwtTokenService tokens, ICurrentUser currentUser, ILogger<AuthService> logger)
    {
        _db = db;
        _tokens = tokens;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<LoginResponseDto> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLower();
        var user = await _db.Users
            .Include(u => u.Room).ThenInclude(r => r!.Building)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized, ct);

        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Failed login attempt for {Email}", email);
            throw new UnauthorizedException(InvalidCredentials);
        }

        var (token, expiresAt) = _tokens.CreateToken(user);
        _logger.LogInformation("User {UserId} ({Role}) logged in", user.Id, user.Role);
        return new LoginResponseDto(token, expiresAt, ToDto(user));
    }

    public async Task<UserDto> GetCurrentAsync(CancellationToken ct = default)
    {
        var id = _currentUser.UserId;
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Room).ThenInclude(r => r!.Building)
            .FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new UnauthorizedException("Użytkownik nie istnieje.");
        return ToDto(user);
    }

    private static UserDto ToDto(User u) => new(
        u.Id,
        u.FirstName + " " + u.LastName,
        u.Email,
        u.Role,
        u.RoomId,
        u.Room == null ? null : u.Room.Building.Name + ", pokój " + u.Room.Number);
}
