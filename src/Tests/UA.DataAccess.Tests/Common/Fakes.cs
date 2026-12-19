using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.DataAccess.Tests.Common;

public sealed class FixedClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);
}

public sealed class FakeUser : ICurrentUser
{
    public int? UserId { get; set; }

    public bool IsAuthenticated => UserId is not null;

    public IReadOnlyCollection<string> Roles => [];

    public string? ActingRole => null;

    public bool IsInRole(string role) => false;

    public IReadOnlyCollection<int> GetDepartmentIds(string role) => [];
}
