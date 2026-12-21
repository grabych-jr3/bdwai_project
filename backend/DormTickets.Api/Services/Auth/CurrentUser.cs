using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;

namespace DormTickets.Api.Services.Auth;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public int UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirst("sub")?.Value;
            return int.TryParse(value, out var id)
                ? id
                : throw new UnauthorizedException("Wymagane uwierzytelnienie.");
        }
    }

    public UserRole Role
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirst("role")?.Value;
            return Enum.TryParse<UserRole>(value, out var role)
                ? role
                : throw new UnauthorizedException("Wymagane uwierzytelnienie.");
        }
    }

    public bool IsInRole(UserRole role) => Role == role;
}
