using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class UserAccountServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly INotificationQueue _notifications = Substitute.For<INotificationQueue>();
    private readonly AuditContext _auditContext = new();
    private readonly FakeUser _user = new(99);
    private readonly Role _administrator = new()
    {
        Id = 18, Code = Roles.SystemAdministrator, Name = "System Administrator", ScopeType = RoleScopeType.Technical,
        GrantedThrough = RoleGrant.Administrator
    };
    private readonly Role _chairman = new()
    {
        Id = 5, Code = Roles.DepartmentChairman, Name = "Department Chairman", ScopeType = RoleScopeType.Department,
        GrantedThrough = RoleGrant.Administrator
    };
    private readonly Role _registrar = new()
    {
        Id = 11, Code = Roles.Registrar, Name = "Registrar", ScopeType = RoleScopeType.Office, GrantedThrough = RoleGrant.Administrator,
        NeedsAuthorization = true
    };
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly UserAccount _account = new()
    {
        Id = 1, UserName = "admin", DisplayName = "Admin", Email = "admin@example.test", EmailVerifiedAt = DateTimeOffset.UnixEpoch,
        Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid(), RowVersion = [1]
    };
    private readonly List<UserAccount> _accounts;
    private readonly List<UserRole> _userRoles = [];
    private readonly List<VerificationToken> _tokens = [];
    private readonly List<Employee> _employees = [];
    private readonly List<Student> _students = [];
    private readonly List<StudentRecordChange> _studentChanges = [];
    private readonly UserAccountService _service;

    public UserAccountServiceTests()
    {
        _accounts = [_account];
        Hold(_account, _administrator);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Task>>()());
        _service = new UserAccountService(_accounts.AsRepository(), _userRoles.AsRepository(),
            new List<Role> { _administrator, _chairman, _registrar }.AsRepository(),
            new List<Department> { new() { Id = 2 }, new() { Id = 3, IsActive = false } }.AsRepository(), _tokens.AsRepository(),
            _employees.AsRepository(), new List<ExternalExaminer>().AsRepository(), _students.AsRepository(),
            new StudentRecordApproval(_studentChanges.AsRepository(), _approvals, _auditContext), _approvals,
            _unitOfWork, _access, _notifications, _auditContext, _user, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private UserRole Hold(UserAccount account, Role role)
    {
        var held = new UserRole
        {
            Id = _userRoles.Count + 1, UserAccountId = account.Id, UserAccount = account, RoleId = role.Id, Role = role, StartDate = _clock.Today
        };
        account.Roles.Add(held);
        _userRoles.Add(held);
        return held;
    }

    private static CreateUserRequest NewUser(string? email = "new@example.test", string userName = "new", NewRole? role = null) =>
        new(userName, "নতুন শিক্ষক", email, null, null, role);

    private static async Task<string> RefusalAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Message;

    [Fact]
    public async Task BR43_An_administrator_does_not_extend_their_own_access()
    {
        _user.UserId = 1;

        Assert.Contains("your own account", await RefusalAsync(() =>
            _service.AddRoleAsync(1, new NewRole(Roles.DepartmentChairman, 2, _clock.Today, null), Token)), StringComparison.Ordinal);
        Assert.Contains("your own account", await RefusalAsync(() => _service.UpdateAsync(
            new UpdateUserRequest(1, Convert.ToBase64String([1]), "Admin", "admin@example.test", null, _clock.Today.AddDays(30)), Token)), StringComparison.Ordinal);
        Assert.Single(_userRoles);
        Assert.Null(_account.ExpiresOn);

        // The other data of the own account can be changed.
        await _service.UpdateAsync(new UpdateUserRequest(1, Convert.ToBase64String([1]), "New name", "admin@example.test", null, null), Token);
        Assert.Equal("New name", _account.DisplayName);
    }

    [Fact]
    public async Task FRSEC04_Create_makes_an_active_account_and_sends_user_name_and_link()
    {
        var id = await _service.CreateAsync(NewUser(role: new NewRole(Roles.DepartmentChairman, 2, _clock.Today, null)), Token);

        var account = _accounts.Single(a => a.Id == id);
        Assert.Equal((UserAccountStatus.Active, null, "নতুন শিক্ষক"), (account.Status, account.PasswordHash, account.DisplayName));
        Assert.Equal((5, 2), (account.Roles.Single().RoleId, account.Roles.Single().DepartmentId));
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Token);
        await _notifications.Received(1).EnqueueAsync(account, NotificationEventCodes.AccountCreated, "AccountCreated",
            Arg.Is<IReadOnlyDictionary<string, string>>(values => values["UserName"] == "new"), null, Token);
        await _notifications.Received(1).EnqueueAsync(account, NotificationEventCodes.PasswordResetRequested, "AccountCreated",
            Arg.Any<IReadOnlyDictionary<string, string>>(), VerificationPurpose.PasswordReset, Token);
    }

    [Fact]
    public async Task FRSEC04_Create_refuses_a_used_name_a_missing_contact_a_past_end_and_a_closed_department()
    {
        Assert.Contains("is in use", await RefusalAsync(() => _service.CreateAsync(NewUser(userName: " admin "), Token)), StringComparison.Ordinal);
        Assert.Contains("no email address", await RefusalAsync(() => _service.CreateAsync(NewUser(email: " "), Token)), StringComparison.Ordinal);
        Assert.Contains("has passed", await RefusalAsync(() => _service.CreateAsync(
            NewUser() with { ExpiresOn = _clock.Today.AddDays(-1) }, Token)), StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(
            NewUser(role: new NewRole(Roles.DepartmentChairman, 3, _clock.Today, null)), Token));
        Assert.Single(_accounts);
    }

    [Fact]
    public async Task FRSEC04_A_person_may_hold_several_roles_and_signs_in_again_after_a_change()
    {
        var stamp = _account.SecurityStamp;

        await _service.AddRoleAsync(1, new NewRole(Roles.DepartmentChairman, 2, _clock.Today, null), Token);

        Assert.Equal(2, _account.Roles.Count);
        Assert.NotEqual(stamp, _account.SecurityStamp);
        Assert.Contains("already has the role", await RefusalAsync(() => _service.AddRoleAsync(
            1, new NewRole(Roles.DepartmentChairman, 2, _clock.Today, null), Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q10_A_privileged_role_is_given_only_on_a_line_of_an_order()
    {
        _approvals.RequireRoleOrderAsync("SYN-ROLE-2027-0001", 1, _registrar, null, Arg.Any<CancellationToken>()).Returns(41);
        _user.UserId = 98;

        Assert.Contains("Create the account without this role", await RefusalAsync(() =>
            _service.CreateAsync(NewUser(role: new NewRole(Roles.Registrar, null, _clock.Today, null, "SYN-ROLE-2027-0001")), Token)), StringComparison.Ordinal);
        Assert.Contains("order", await RefusalAsync(() =>
            _service.AddRoleAsync(1, new NewRole(Roles.Registrar, null, _clock.Today, null, " "), Token)), StringComparison.Ordinal);
        Assert.Single(_accounts);
        Assert.Single(_userRoles);

        await _service.AddRoleAsync(1, new NewRole(Roles.Registrar, null, _clock.Today, null, "SYN-ROLE-2027-0001"), Token);

        Assert.Equal(41, _account.Roles.Single(r => r.RoleId == 11).ApprovalRecordRoleId);
    }

    [Fact]
    public async Task FRSEC04_Revoked_role_stays_with_its_reason()
    {
        var held = Hold(_account, _chairman);

        await _service.RevokeRoleAsync(1, held.Id, " New chairman ", Token);

        Assert.Equal((_clock.Now, "New chairman"), (held.RevokedAt, held.RevocationReason));
        Assert.Equal(2, _account.Roles.Count);
        Assert.Contains("ended already", await RefusalAsync(() => _service.RevokeRoleAsync(1, held.Id, "x", Token)), StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.RevokeRoleAsync(1, 99, "x", Token));
    }

    [Fact]
    public async Task FRSEC04_The_last_System_Administrator_stays()
    {
        Assert.Contains("only active System Administrator", await RefusalAsync(() => _service.DeactivateAsync(1, "x", Token)), StringComparison.Ordinal);
        Assert.Contains("only active System Administrator", await RefusalAsync(() => _service.RevokeRoleAsync(1, 1, "x", Token)), StringComparison.Ordinal);

        var second = new UserAccount { Id = 2, Status = UserAccountStatus.Deactivated };
        Hold(second, _administrator);
        await RefusalAsync(() => _service.DeactivateAsync(1, "x", Token)); // a deactivated one does not count

        second.Status = UserAccountStatus.Active;
        await RefusalAsync(() => _service.DeactivateAsync(1, "x", Token)); // nor one who never set a password

        second.PasswordHash = "hash";
        await _service.DeactivateAsync(1, "Left the university", Token);
        Assert.Equal(UserAccountStatus.Deactivated, _account.Status);
    }

    [Fact]
    public async Task FRSEC04_Deactivated_account_is_kept_and_can_come_back_with_a_logged_reason()
    {
        _account.Roles.Clear();
        var stamp = _account.SecurityStamp;

        await _service.DeactivateAsync(1, " Left the university ", Token);
        Assert.Equal((UserAccountStatus.Deactivated, "Left the university"), (_account.Status, _auditContext.Summary));
        Assert.NotEqual(stamp, _account.SecurityStamp);
        Assert.Contains("already", await RefusalAsync(() => _service.DeactivateAsync(1, "x", Token)), StringComparison.Ordinal);

        await _service.ReactivateAsync(1, "Came back", Token);
        Assert.Equal((UserAccountStatus.Active, "Came back"), (_account.Status, _auditContext.Summary));

        _account.Status = UserAccountStatus.PendingVerification; // deactivating and reactivating must not skip the check
        Assert.Contains("not confirmed", await RefusalAsync(() => _service.ReactivateAsync(1, "x", Token)), StringComparison.Ordinal);
        Assert.Contains("not confirmed", await RefusalAsync(() => _service.DeactivateAsync(1, "x", Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRSEC04_Update_clears_the_verification_of_a_changed_address()
    {
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "Admin", "admin@example.test", "01712345678", null);

        await _service.UpdateAsync(request, Token);
        Assert.NotNull(_account.EmailVerifiedAt);
        Assert.Equal("01712345678", _account.MobileNumber);

        await _service.UpdateAsync(request with { Email = "other@example.test" }, Token);
        Assert.Null(_account.EmailVerifiedAt);
    }

    [Fact]
    public async Task FRSTU16_The_name_of_a_student_is_changed_only_in_the_student_record()
    {
        _students.Add(new Student { StudentId = "27101001", UserAccountId = 1, EarlierReadmissions = 0, Gender = Gender.Male });
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "Other name", "admin@example.test", null, null);

        Assert.Contains("Registrar's Office", await RefusalAsync(() => _service.UpdateAsync(request, Token)), StringComparison.Ordinal);
        Assert.Equal("Admin", _account.DisplayName);
    }

    private void BeStudent(bool isMigrated) => _students.Add(new Student
    {
        StudentId = "27101001", UserAccountId = 1, EarlierReadmissions = 0, Gender = Gender.Male, ImportBatchId = isMigrated ? 5 : null,
        Section = new Section { Batch = new Batch { Program = new UA.Entities.Academics.Program { DepartmentId = 2 } } }
    });

    [Fact]
    public async Task FRSTU16_Another_email_of_a_student_needs_a_paper_approval()
    {
        BeStudent(isMigrated: true);
        _approvals.RequireAsync("REG-RECO-2027-0001", ApprovalTypeCodes.StudentRecordChange, 2, null, Token).Returns(77);
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "Admin", "other@example.test", "01712345678", null);

        Assert.Contains("paper approval", await RefusalAsync(() => _service.UpdateAsync(request, Token)), StringComparison.Ordinal);
        Assert.Contains("reason", await RefusalAsync(() => _service.UpdateAsync(request with { ApprovalReferenceNo = "REG-RECO-2027-0001" }, Token)), StringComparison.Ordinal);
        Assert.Contains("cannot be removed", await RefusalAsync(() => _service.UpdateAsync(request with { Email = null }, Token)), StringComparison.Ordinal);
        Assert.Equal(("admin@example.test", 0), (_account.Email, _studentChanges.Count));

        await _service.UpdateAsync(request with { ApprovalReferenceNo = " REG-RECO-2027-0001 ", ApprovalReason = " New mailbox " }, Token);

        Assert.Equal(("other@example.test", null), (_account.Email, _account.EmailVerifiedAt));
        var change = Assert.Single(_studentChanges);
        Assert.Equal(("27101001", 77, "New mailbox"), (change.StudentId, change.ApprovalRecordId, change.Reason));
        Assert.Contains("REG-RECO-2027-0001", _auditContext.Summary, StringComparison.Ordinal);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
        Assert.True((await _service.GetAsync(1, Token)).IsStudent);
    }

    [Theory]
    [InlineData(true, null)] // a gap of the old records
    [InlineData(false, "paper approval")]
    public async Task FRSTU16_A_missing_email_of_a_migrated_student_is_filled_without_an_approval(bool isMigrated, string? expected)
    {
        BeStudent(isMigrated);
        (_account.Email, _account.MobileNumber) = (null, "01712345678");
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "Admin", "new@example.test", "01712345678", null);

        if (expected is null)
            await _service.UpdateAsync(request, Token);
        else
            Assert.Contains(expected, await RefusalAsync(() => _service.UpdateAsync(request, Token)), StringComparison.Ordinal);

        Assert.Equal(isMigrated ? "new@example.test" : null, _account.Email);
        Assert.Empty(_studentChanges);
    }

    [Fact]
    public async Task FRSTU16_The_phone_of_a_student_needs_no_approval()
    {
        BeStudent(isMigrated: false);

        await _service.UpdateAsync(new UpdateUserRequest(1, Convert.ToBase64String([1]), "Admin", "admin@example.test", "01812345678", null), Token);

        Assert.Equal("01812345678", _account.MobileNumber);
    }

    [Fact]
    public async Task FRFAC01_The_name_of_a_person_with_a_profile_is_changed_only_in_the_profile()
    {
        _employees.Add(new Employee { Id = 1, UserAccountId = 1, NameEnglish = "Admin" });
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "Other name", "admin@example.test", "01712345678", null);

        Assert.Contains("profile", await RefusalAsync(() => _service.UpdateAsync(request, Token)), StringComparison.Ordinal);
        Assert.Equal(("Admin", null), (_account.DisplayName, _account.MobileNumber));

        await _service.UpdateAsync(request with { DisplayName = "Admin" }, Token);
        Assert.Equal("01712345678", _account.MobileNumber);
    }

    [Theory]
    [InlineData(null, 1)] // nobody could sign in without a new link
    [InlineData("hash", 0)]
    public async Task FRSEC04_Links_sent_to_an_old_address_stop_working(string? passwordHash, int newLinks)
    {
        _account.PasswordHash = passwordHash;
        _tokens.Add(new VerificationToken { UserAccountId = 1, Purpose = VerificationPurpose.PasswordReset, Destination = "admin@example.test" });
        _tokens.Add(new VerificationToken { UserAccountId = 1, Purpose = VerificationPurpose.SignIn, Destination = "admin@example.test" }); // FR-SEC-02
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "New name", "admin@example.test", null, null);

        await _service.UpdateAsync(request, Token);
        Assert.All(_tokens, token => Assert.Null(token.UsedAt));

        await _service.UpdateAsync(request with { Email = "right@example.test" }, Token);
        Assert.All(_tokens, token => Assert.Equal(_clock.Now, token.UsedAt));
        await _notifications.Received(newLinks).EnqueueAsync(_account, NotificationEventCodes.PasswordResetRequested, Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(), VerificationPurpose.PasswordReset, Token);
    }

    [Fact]
    public async Task FRSEC04_The_last_System_Administrator_gets_no_last_day()
    {
        var request = new UpdateUserRequest(1, Convert.ToBase64String([1]), "Admin", "admin@example.test", null, _clock.Today.AddDays(30));

        Assert.Contains("only active System Administrator", await RefusalAsync(() => _service.UpdateAsync(request, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR12_Update_refuses_an_outdated_form() => await Assert.ThrowsAsync<ConcurrencyException>(() =>
        _service.UpdateAsync(new UpdateUserRequest(1, Convert.ToBase64String([0]), "Admin", "a@example.test", null, null), Token));

    [Fact]
    public async Task SR04_Every_action_needs_its_permission()
    {
        _access.RequireForAsync(Arg.Any<string>(), null, Token).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(new UserSearchRequest(null, null, null, 1), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await _access.Received(2).RequireForAsync(Permissions.UserView, null, Token);

        _access.ClearReceivedCalls();
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CreateAsync(NewUser(), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.UpdateAsync(new UpdateUserRequest(1, "", "", null, null, null), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.AddRoleAsync(1, new NewRole("", null, _clock.Today, null), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RevokeRoleAsync(1, 1, "x", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.DeactivateAsync(1, "x", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ReactivateAsync(1, "x", Token));
        await _access.Received(6).RequireForAsync(Permissions.UserManage, null, Token);
    }

    [Fact]
    public async Task FRSEC04_Search_finds_by_name_role_and_status()
    {
        Hold(_account, _chairman).Department = new Department { Code = "BBA" };
        _accounts.Add(new UserAccount { Id = 2, UserName = "other", DisplayName = "Other", Email = "", MobileNumber = "", Status = UserAccountStatus.Deactivated });
        _account.MobileNumber = "";

        var all = await _service.SearchAsync(new UserSearchRequest(null, null, null, 1), Token);
        Assert.Equal((2, 1), (all.TotalCount, all.TotalPages));
        Assert.Equal(["Department Chairman (BBA)", "System Administrator"], all.Items[0].RoleNames);

        Assert.Equal(1, Assert.Single((await _service.SearchAsync(new UserSearchRequest(null, Roles.DepartmentChairman, null, 1), Token)).Items).Id);
        Assert.Equal(2, Assert.Single((await _service.SearchAsync(new UserSearchRequest("oth", null, "Deactivated", 1), Token)).Items).Id);
    }
}
