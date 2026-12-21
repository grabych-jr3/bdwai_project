using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services.Auth;

public class AuthService : IAuthService
{
    public const string PendingApproval = "Konto oczekuje na zatwierdzenie przez administratora.";
    public const string RegisteredMessage = "Konto zostało utworzone i oczekuje na zatwierdzenie przez administratora.";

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

        // Checked only after the password, so the account state is not revealed to someone who does not know it.
        if (!user.IsApproved)
        {
            _logger.LogWarning("Login of not yet approved user {UserId} rejected", user.Id);
            throw new ForbiddenException(PendingApproval);
        }

        var (token, expiresAt) = _tokens.CreateToken(user);
        _logger.LogInformation("User {UserId} ({Role}) logged in", user.Id, user.Role);
        return new LoginResponseDto(token, expiresAt, ToDto(user));
    }

    public async Task<RegisterResponseDto> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
    {
        var firstName = InputGuard.RequireText(dto.FirstName, "Imię", 2, 50);
        var lastName = InputGuard.RequireText(dto.LastName, "Nazwisko", 2, 50);
        var email = InputGuard.RequireText(dto.Email, "Adres e-mail", 5, 100).ToLower();
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new BadRequestException("Niepoprawny format adresu e-mail.");

        var password = dto.Password ?? string.Empty;
        if (password.Length < 8 || password.Length > 100)
            throw new BadRequestException("Hasło musi mieć od 8 do 100 znaków.");
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new BadRequestException("Hasło musi zawierać co najmniej jedną literę i jedną cyfrę.");

        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email, ct))
            throw new ConflictException("Konto z takim adresem e-mail już istnieje.");
        if (!await _db.Rooms.AnyAsync(r => r.Id == dto.RoomId, ct))
            throw new NotFoundException($"Nie znaleziono pokoju o id {dto.RoomId}.");

        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Role = UserRole.Resident,
            RoomId = dto.RoomId,
            IsApproved = false
        };
        user.PasswordHash = _hasher.HashPassword(user, password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Resident {UserId} registered (room {RoomId}), waiting for approval", user.Id, user.RoomId);
        return new RegisterResponseDto(RegisteredMessage);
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
        u.Room == null ? null : u.Room.Building.Name + ", pokój " + u.Room.Number,
        u.IsApproved);
}
