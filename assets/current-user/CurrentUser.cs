using Application.Interfaces.MarkerInterfaces;
using System.Security.Claims;
using Application.Common.Security;
using Application.Interfaces;
using Domain.Enums;

namespace Presentation.Identity;

internal sealed class CurrentUser : ICurrentUser, IScopedService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsIdentity? Identity =>
        _httpContextAccessor.HttpContext?.User.Identity is ClaimsIdentity { IsAuthenticated: true } identity
            ? identity
            : null;

    public Guid? UserId
    {
        get
        {
            var identity = Identity;
            var subject = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? identity?.FindFirst("sub")?.Value;

            return Guid.TryParse(subject, out var id) && id != Guid.Empty ? id : null;
        }
    }

    public Guid? SessionId =>
        Guid.TryParse(Identity?.FindFirst("sid")?.Value, out var id) && id != Guid.Empty
            ? id
            : null;

    public Guid? CompanyId =>
        Guid.TryParse(Identity?.FindFirst(AuthenticationClaimNames.CompanyId)?.Value, out var id) && id != Guid.Empty
            ? id
            : null;

    public bool IsAuthenticated => Identity is not null;

    public UserRole? Role
    {
        get
        {
            var identity = Identity;
            var value = identity?.FindFirst(ClaimTypes.Role)?.Value
                ?? identity?.FindFirst("role")?.Value;

            return Enum.TryParse<UserRole>(value, out var role) && Enum.GetName(role) == value
                ? role
                : null;
        }
    }
}
