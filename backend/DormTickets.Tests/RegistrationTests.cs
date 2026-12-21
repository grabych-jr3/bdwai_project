using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using DormTickets.Api.Services.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DormTickets.Tests;

public class RegistrationTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();

    public void Dispose() => _db.Dispose();

    private AuthService Auth() => new(
        _db,
        new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "DormTickets",
            Audience = "DormTickets.Client",
            Key = "unit-test-signing-key-with-at-least-32-chars!",
            ExpiresMinutes = 60
        })),
        FakeCurrentUser.Admin(),
        NullLogger<AuthService>.Instance);

    private UserService Users() => new(_db, FakeCurrentUser.Admin(), NullLogger<UserService>.Instance);

    private static RegisterDto Registration(string email = "nowy.mieszkaniec@example.com", string password = "Haslo1234") =>
        new("Jan", "Nowak", email, password, 1);

    private async Task<User> RegisterAsync(string email = "nowy.mieszkaniec@example.com")
    {
        await Auth().RegisterAsync(Registration(email));
        return await _db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
    }

    [Fact]
    public async Task RegisterAsync_CreatesUnapprovedResident()
    {
        var response = await Auth().RegisterAsync(Registration());

        Assert.Equal("Konto zostało utworzone i oczekuje na zatwierdzenie przez administratora.", response.Message);
        var user = await _db.Users.SingleAsync(u => u.Email == "nowy.mieszkaniec@example.com");
        Assert.False(user.IsApproved);
        Assert.Equal(UserRole.Resident, user.Role);
        Assert.Equal(1, user.RoomId);
        Assert.NotEqual("Haslo1234", user.PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            Auth().RegisterAsync(Registration("ANNA.KOWALSKA@uken-akademik.pl")));
    }

    [Theory]
    [InlineData("krot1")]
    [InlineData("Haslo12")]
    [InlineData("tylkoliterytylko")]
    [InlineData("1234567890")]
    public async Task RegisterAsync_WeakPassword_ThrowsBadRequest(string password)
    {
        await Assert.ThrowsAsync<BadRequestException>(() => Auth().RegisterAsync(Registration(password: password)));
    }

    [Fact]
    public async Task RegisterAsync_UnknownRoom_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            Auth().RegisterAsync(new RegisterDto("Jan", "Nowak", "x@example.com", "Haslo1234", 999)));
    }

    [Fact]
    public async Task LoginAsync_BeforeApproval_ThrowsForbidden()
    {
        await RegisterAsync();

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Auth().LoginAsync("nowy.mieszkaniec@example.com", "Haslo1234"));
        Assert.Equal("Konto oczekuje na zatwierdzenie przez administratora.", ex.Message);
    }

    [Fact]
    public async Task LoginAsync_NotApprovedWithWrongPassword_ThrowsUnauthorized()
    {
        await RegisterAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            Auth().LoginAsync("nowy.mieszkaniec@example.com", "zle-haslo1"));
    }

    [Fact]
    public async Task ApproveAsync_ThenLogin_Succeeds()
    {
        var user = await RegisterAsync();

        await Users().ApproveAsync(user.Id);
        var result = await Auth().LoginAsync("nowy.mieszkaniec@example.com", "Haslo1234");

        Assert.Equal(UserRole.Resident, result.User.Role);
        Assert.True(result.User.IsApproved);
    }

    [Fact]
    public async Task GetPendingAsync_ListsOnlyUnapprovedUsers()
    {
        var user = await RegisterAsync();

        var pending = await Users().GetPendingAsync();

        Assert.Equal(user.Id, Assert.Single(pending).Id);
    }

    [Fact]
    public async Task RejectAsync_PendingUser_DeletesAccount()
    {
        var user = await RegisterAsync();

        await Users().RejectAsync(user.Id);

        Assert.False(await _db.Users.AnyAsync(u => u.Id == user.Id));
    }

    [Fact]
    public async Task RejectAsync_ApprovedUser_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() => Users().RejectAsync(5));
        Assert.True(await _db.Users.AnyAsync(u => u.Id == 5));
    }

    [Fact]
    public async Task ApproveAsync_UnknownUser_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => Users().ApproveAsync(999));

    [Fact]
    public void Model_InsertsExplicitFalseInsteadOfDatabaseDefault()
    {
        // HasDefaultValue(true) alone would silently turn IsApproved = false into true on insert.
        var property = _db.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.IsApproved))!;
        Assert.Equal(true, property.Sentinel);
    }
}
