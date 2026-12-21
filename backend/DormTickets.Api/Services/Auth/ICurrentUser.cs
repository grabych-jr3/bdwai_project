using DormTickets.Api.Entities;

namespace DormTickets.Api.Services.Auth;

/// <summary>The user making the current request (taken from the JWT).</summary>
public interface ICurrentUser
{
    int UserId { get; }
    UserRole Role { get; }
    bool IsInRole(UserRole role);
}
