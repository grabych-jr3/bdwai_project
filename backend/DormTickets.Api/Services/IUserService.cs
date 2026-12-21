using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Services;

public interface IUserService
{
    Task<List<UserDto>> GetAllAsync(UserRole? role, CancellationToken ct = default);
}
