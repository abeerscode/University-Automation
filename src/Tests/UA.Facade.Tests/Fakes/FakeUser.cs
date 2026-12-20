using UA.Framework.Security;

namespace UA.Facade.Tests.Fakes;

public sealed class FakeUser(int? userId, params HeldRole[] heldRoles) : ICurrentUser
{
    public int? UserId { get; set; } = userId;

    public IReadOnlyCollection<HeldRole> HeldRoles { get; set; } = heldRoles;
}
