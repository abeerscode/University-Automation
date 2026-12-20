using Microsoft.Extensions.Options;
using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Options;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class FirstAdministratorServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly List<UserAccount> _accounts = [];
    private readonly List<UserRole> _userRoles = [];
    private readonly Role _role = new() { Id = 18, Code = Roles.SystemAdministrator };
    private readonly FirstAdministratorOptions _options = new() { UserName = "admin", Password = "Correct-Horse-1", Email = "admin@example.edu" };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<bool> EnsureAsync() => new FirstAdministratorService(
        _accounts.AsRepository(), _userRoles.AsRepository(), new List<Role> { _role }.AsRepository(), Substitute.For<IUnitOfWork>(),
        Substitute.For<IPasswordHasher>(), Options.Create(_options), _clock).EnsureExistsAsync(Token);

    [Fact]
    public async Task FRSEC04_First_administrator_is_made_from_the_settings()
    {
        Assert.True(await EnsureAsync());

        var account = Assert.Single(_accounts);
        Assert.Equal(("admin", UserAccountStatus.Active), (account.UserName, account.Status));
        Assert.Equal((18, _clock.Today), (Assert.Single(account.Roles).RoleId, account.Roles.Single().StartDate));
    }

    [Fact]
    public async Task FRSEC04_Nothing_happens_when_an_administrator_exists()
    {
        _userRoles.Add(new UserRole
        {
            Role = _role, StartDate = _clock.Today, UserAccount = new UserAccount { Status = UserAccountStatus.Active }
        });

        Assert.True(await EnsureAsync());
        Assert.Empty(_accounts);
    }

    [Fact]
    public async Task FRSEC02_The_first_administrator_needs_an_address_for_the_code()
    {
        _options.Email = " ";

        await Assert.ThrowsAsync<InvalidOperationException>(EnsureAsync);
        Assert.Empty(_accounts);
    }

    [Theory]
    [InlineData("admin", null, null, "admin@example.edu")]
    [InlineData("admin", "own@example.edu", null, "own@example.edu")]
    [InlineData("admin", null, "01700000000", null)]
    [InlineData("other", null, null, null)]
    public async Task FRSEC02_Only_the_named_administrator_without_an_address_gets_the_one_of_the_settings(
        string userName, string? email, string? mobileNumber, string? expected)
    {
        var account = new UserAccount { UserName = userName, Status = UserAccountStatus.Active, Email = email, MobileNumber = mobileNumber };
        _userRoles.Add(new UserRole { Role = _role, StartDate = _clock.Today, UserAccount = account });

        Assert.True(await EnsureAsync());

        Assert.Equal(expected, account.Email);
    }

    [Fact]
    public async Task FRSEC04_An_expired_administrator_is_replaced()
    {
        _userRoles.Add(new UserRole
        {
            Role = _role, StartDate = _clock.Today,
            UserAccount = new UserAccount { Status = UserAccountStatus.Active, ExpiresOn = _clock.Today.AddDays(-1) }
        });

        Assert.True(await EnsureAsync());
        Assert.Single(_accounts);
    }

    [Fact]
    public async Task FRSEC04_Missing_settings_are_reported()
    {
        _options.Password = null;

        Assert.False(await EnsureAsync());
        Assert.Empty(_accounts);
    }

    [Fact]
    public async Task FRSEC04_User_name_in_use_is_not_taken_over()
    {
        _accounts.Add(new UserAccount { UserName = "admin", Status = UserAccountStatus.Deactivated });

        Assert.False(await EnsureAsync());
        Assert.Single(_accounts);
    }

    [Fact]
    public async Task FRSEC01_Weak_first_password_is_refused()
    {
        _options.Password = "Password123";

        await Assert.ThrowsAsync<InvalidOperationException>(EnsureAsync);
    }
}
