using Domain.Enums;

namespace Application.Interfaces;

/// <summary>
/// Provides identity information from the authenticated request principal.
/// Callers must separately verify current permissions and access to the target resource.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? SessionId { get; }
    Guid? CompanyId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
}
