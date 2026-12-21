using DormTickets.Api.Entities;
using DormTickets.Api.Services.Auth;

namespace DormTickets.Tests;

internal class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser(int userId, UserRole role)
    {
        UserId = userId;
        Role = role;
    }

    public int UserId { get; }
    public UserRole Role { get; }
    public bool IsInRole(UserRole role) => Role == role;

    // IDs of the seeded users (see SeedData).
    public static FakeCurrentUser Admin() => new(1, UserRole.Admin);
    public static FakeCurrentUser Staff(int id = 2) => new(id, UserRole.Staff);
    public static FakeCurrentUser Resident(int id = 5) => new(id, UserRole.Resident);
}
