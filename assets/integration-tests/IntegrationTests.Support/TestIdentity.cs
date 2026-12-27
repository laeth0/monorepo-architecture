using Application.Interfaces;
using Domain.Enums;

namespace IntegrationTests.Support;

// Example multi-tenant identity. Keep its members in step with ICurrentUser.
/// <summary>The signed-in person a use case runs as. It mirrors what the API reads from the access token.</summary>
public sealed record TestIdentity(Guid UserId, Guid SessionId, Guid? CompanyId, UserRole Role);

/// <summary>Holds the identity of one dependency-injection scope. A scope without one runs as the real HTTP user.</summary>
internal sealed class TestIdentityHolder
{
    public TestIdentity? Identity { get; set; }
}

internal sealed class FixedCurrentUser : ICurrentUser
{
    private readonly TestIdentity _identity;

    public FixedCurrentUser(TestIdentity identity)
    {
        _identity = identity;
    }

    public Guid? UserId => _identity.UserId;
    public Guid? SessionId => _identity.SessionId;
    public Guid? CompanyId => _identity.CompanyId;
    public UserRole? Role => _identity.Role;
    public bool IsAuthenticated => true;
}
