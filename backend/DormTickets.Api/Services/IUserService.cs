using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Services;

public interface IUserService
{
    Task<List<UserDto>> GetAllAsync(UserRole? role, CancellationToken ct = default);

    /// <summary>Self-registered accounts waiting for approval (oldest first).</summary>
    Task<List<UserDto>> GetPendingAsync(CancellationToken ct = default);

    /// <summary>Approves an account (idempotent for already approved accounts).</summary>
    Task ApproveAsync(int id, CancellationToken ct = default);

    /// <summary>Rejects a registration: deletes the not yet approved account.</summary>
    Task RejectAsync(int id, CancellationToken ct = default);
}
