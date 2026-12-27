using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

/// <summary>SEC1c: the list of who may order which appointment, and how it changes (Q-12, Q-19 to Q-23).</summary>
public class AppointingAuthorityServiceTests
{
    private const string Decision = "SYN-AUTH-2027-0001";
    private const int First = 7, Second = 8, Recorder = 4;

    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(First);
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly Role _registrar = Privileged(13, Roles.Registrar, "Registrar");
    private readonly Role _accountant = Privileged(15, Roles.Accountant, "Accountant");
    private readonly Role _administrator = Privileged(18, Roles.SystemAdministrator, "System Administrator");
    private readonly ApprovingBody _syndicate = new() { Id = 1, Code = ApprovingBodyCodes.Syndicate, Name = "Syndicate" };
    private readonly ApprovingBody _council = new() { Id = 2, Code = ApprovingBodyCodes.AcademicCouncil, Name = "Academic Council" };
    private readonly ApprovingBody _registrarOffice;
    private readonly ApprovalRecord _record = new() { Id = 31, ReferenceNo = Decision, Subject = "Decision", IsCurrent = true, CreatedBy = Recorder };
    private readonly Dictionary<int, UserAccount> _people = new()
    {
        [First] = new UserAccount { Id = First, DisplayName = "First" }, [Second] = new UserAccount { Id = Second, DisplayName = "Second" }
    };
    private readonly List<AppointingAuthority> _entries = [];
    private readonly List<AppointingAuthorityChange> _changes = [];
    private readonly List<UserRole> _userRoles = [];
    private readonly List<ActingAppointment> _appointments = [];
    private readonly AppointingAuthorityService _service;

    public AppointingAuthorityServiceTests()
    {
        _registrarOffice = new ApprovingBody { Id = 3, Code = ApprovingBodyCodes.Registrar, Name = "Registrar", OfficeRoleId = 13, OfficeRole = _registrar };
        UseScope(isUniversityWide: true);
        _approvals.RequireAsync(Decision, ApprovalTypeCodes.AppointingAuthority, null, ApprovingBodyCodes.Syndicate, Arg.Any<CancellationToken>()).Returns(31);
        Give(First, _administrator);
        Give(Second, _administrator);
        _service = new AppointingAuthorityService(_entries.AsRepository(), _changes.AsRepository(), new List<ApprovalRecord> { _record }.AsRepository(),
            new List<ApprovingBody> { _syndicate, _council, _registrarOffice }.AsRepository(),
            new List<Role> { _registrar, _accountant, _administrator, new() { Id = 3, Code = Roles.Teacher, Name = "Teacher" } }.AsRepository(),
            _userRoles.AsRepository(), _appointments.AsRepository(), _approvals, _unitOfWork, _access, _user, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Role Privileged(int id, string code, string name) => new()
    {
        Id = id, Code = code, Name = name, ScopeType = RoleScopeType.University, NeedsAuthorization = true, CanBeActing = code != Roles.SystemAdministrator
    };

    private static NewAppointingAuthority Request(string role = Roles.Accountant, string body = ApprovingBodyCodes.AcademicCouncil, string kind = "Acting") =>
        new(kind, role, body, Decision, " The council asked for it ");

    private void UseScope(bool isUniversityWide) => _access.FindScopeAsync(Permissions.AppointingAuthorityManage, Arg.Any<CancellationToken>())
        .Returns(new AccessScopeDto(isUniversityWide, [], []));

    private void Give(int userId, Role role, int startsInDays = 0, int? endsInDays = null) => _userRoles.Add(new UserRole
    {
        UserAccountId = userId, RoleId = role.Id, Role = role, StartDate = _clock.Today.AddDays(startsInDays),
        EndDate = endsInDays is { } days ? _clock.Today.AddDays(days) : null
    });

    private AppointingAuthority InForce(Role role, ApprovingBody body, AppointmentKind kind = AppointmentKind.Acting)
    {
        var entry = new AppointingAuthority
        {
            Id = _entries.Count + 1, AppointmentKind = kind, RoleId = role.Id, Role = role, ApprovingBodyId = body.Id, ApprovingBody = body,
            Status = AppointingAuthorityStatus.InForce, InForceFrom = _clock.Now.AddDays(-20)
        };
        _entries.Add(entry);
        return entry;
    }

    /// <summary>A change entered by the first administrator, as the database would return it.</summary>
    private AppointingAuthorityChange Waiting(AppointingAuthority entry, AuthorityChangeType type)
    {
        var change = new AppointingAuthorityChange
        {
            Id = _changes.Count + 1, AppointingAuthorityId = entry.Id, AppointingAuthority = entry, ChangeType = type, ApprovalRecordId = 31,
            ApprovalRecord = _record, Reason = "Decided", RequestedById = First, RequestedBy = _people[First], RequestedAt = _clock.Now
        };
        if (type == AuthorityChangeType.Add)
            (entry.Status, entry.InForceFrom) = (AppointingAuthorityStatus.Proposed, null);
        entry.Changes.Add(change);
        _changes.Add(change);
        return change;
    }

    private static async Task<string> RefusalAsync(Func<Task> action, string? ruleId = null)
    {
        var refusal = await Assert.ThrowsAsync<BusinessRuleException>(action);
        if (ruleId is not null)
            Assert.Equal(ruleId, refusal.RuleId);
        return refusal.Message;
    }

    [Fact]
    public async Task Q20_Q21_An_entry_is_proposed_with_the_decision_of_the_Syndicate_and_does_not_count_yet()
    {
        var id = await _service.ProposeAsync(Request(), Token);

        var entry = _entries.Single(e => e.Id == id);
        Assert.Equal((AppointmentKind.Acting, 15, 2, AppointingAuthorityStatus.Proposed, null),
            (entry.AppointmentKind, entry.RoleId, entry.ApprovingBodyId, entry.Status, entry.InForceFrom));
        var change = Assert.Single(entry.Changes);
        Assert.Equal((AuthorityChangeType.Add, 31, "The council asked for it", First, _clock.Now, AuthorityChangeStatus.Pending),
            (change.ChangeType, change.ApprovalRecordId, change.Reason, change.RequestedById, change.RequestedAt, change.Status));
        await _access.Received().RequireForAsync(Permissions.AppointingAuthorityManage, null, Token);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
    }

    [Fact]
    public async Task Q20_Without_a_current_decision_of_the_Syndicate_nothing_is_proposed()
    {
        _approvals.RequireAsync("SYN-AUTH-2027-0009", ApprovalTypeCodes.AppointingAuthority, null, ApprovingBodyCodes.Syndicate, Arg.Any<CancellationToken>())
            .ThrowsAsync(new BusinessRuleException("BR-41", "none"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ProposeAsync(Request() with { ReferenceNo = "SYN-AUTH-2027-0009" }, Token));

        _record.CreatedBy = null;
        Assert.Contains("Nobody is known", await RefusalAsync(() => _service.ProposeAsync(Request(), Token), "BR-43"), StringComparison.Ordinal);
        Assert.Empty(_entries);
    }

    [Fact]
    public async Task Q12_An_entry_that_makes_no_sense_or_is_there_already_is_refused()
    {
        InForce(_accountant, _council);

        Assert.Contains("may order the appointment of acting Accountant already", await RefusalAsync(() => _service.ProposeAsync(Request(), Token)), StringComparison.Ordinal);
        Assert.Contains("own holder", await RefusalAsync(() =>
            _service.ProposeAsync(Request(Roles.Registrar, ApprovingBodyCodes.Registrar), Token)), StringComparison.Ordinal);
        Assert.Contains("cannot be changed here", await RefusalAsync(() =>
            _service.ProposeAsync(Request(Roles.SystemAdministrator, kind: "Permanent"), Token)), StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ProposeAsync(Request(kind: "7"), Token));

        await _service.ProposeAsync(Request(kind: "Permanent"), Token); // one kind says nothing about the other (Q-23)
        Assert.Contains("waits for confirmation already", await RefusalAsync(() =>
            _service.ProposeAsync(Request(kind: "Permanent"), Token)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, null, false)] // the Registrar today
    [InlineData(10, null, false)] // from a later day
    [InlineData(-30, -1, true)] // no longer
    public async Task Q22_The_holder_of_the_office_does_not_propose_an_entry_for_it(int startsInDays, int? endsInDays, bool isAllowed)
    {
        Give(First, _registrar, startsInDays, endsInDays);
        var propose = () => _service.ProposeAsync(Request(body: ApprovingBodyCodes.Registrar), Token);

        if (isAllowed)
            await propose();
        else
            Assert.Contains("the role Registrar", await RefusalAsync(propose, "BR-43"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q22_An_acting_holder_of_the_role_does_not_propose_or_decide()
    {
        var change = Waiting(InForce(_accountant, _council), AuthorityChangeType.Add);
        _appointments.Add(new ActingAppointment
        {
            UserAccountId = Second, Role = _accountant, StartDate = _clock.Today.AddDays(5), EndDate = _clock.Today.AddDays(9)
        });
        _user.UserId = Second;

        Assert.Contains("the role Accountant", await RefusalAsync(() => _service.DecideAsync(change.Id, true, null, Token), "BR-43"), StringComparison.Ordinal);
        Assert.Contains("the role Accountant", await RefusalAsync(() =>
            _service.ProposeAsync(Request(kind: "Permanent"), Token), "BR-43"), StringComparison.Ordinal);
        Assert.Equal(AuthorityChangeStatus.Pending, change.Status);
    }

    [Fact]
    public async Task Q22_A_second_administrator_puts_the_entry_in_force()
    {
        var entry = InForce(_accountant, _council);
        var change = Waiting(entry, AuthorityChangeType.Add);
        _clock.Now = _clock.Now.AddHours(3);

        Assert.Contains("yourself", await RefusalAsync(() => _service.DecideAsync(change.Id, true, null, Token), "BR-43"), StringComparison.Ordinal);
        Assert.Equal(AppointingAuthorityStatus.Proposed, entry.Status);

        _user.UserId = Second;
        await _service.DecideAsync(change.Id, true, " ", Token);

        Assert.Equal((AppointingAuthorityStatus.InForce, _clock.Now), (entry.Status, entry.InForceFrom));
        Assert.Equal((AuthorityChangeStatus.Confirmed, Second, _clock.Now, null), (change.Status, change.DecidedById, change.DecidedAt, change.DecisionNote));
        Assert.Equal(_clock.Now, _record.UpdatedAt); // a correction at the same moment conflicts (SR-12)
        Assert.Contains("does not wait any more", await RefusalAsync(() => _service.DecideAsync(change.Id, false, "x", Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q22_The_person_who_recorded_the_decision_does_not_confirm()
    {
        var change = Waiting(InForce(_accountant, _council), AuthorityChangeType.Add);
        _record.CreatedBy = Second;
        _user.UserId = Second;

        Assert.Contains("recorded the Syndicate's decision yourself", await RefusalAsync(() =>
            _service.DecideAsync(change.Id, true, null, Token), "BR-43"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q22_A_requester_who_got_an_interest_since_blocks_the_confirmation_but_not_the_rejection()
    {
        var entry = InForce(_accountant, _registrarOffice);
        var change = Waiting(entry, AuthorityChangeType.Add);
        Give(First, _registrar, startsInDays: 3);
        _user.UserId = Second;

        Assert.Contains("person who entered this change", await RefusalAsync(() =>
            _service.DecideAsync(change.Id, true, null, Token), "BR-43"), StringComparison.Ordinal);
        await _service.DecideAsync(change.Id, false, "Enter it again", Token);
        Assert.Equal(AppointingAuthorityStatus.NotAdopted, entry.Status);
    }

    [Fact]
    public async Task Q22_A_rejection_needs_a_reason_and_leaves_the_list_as_it_was()
    {
        var added = InForce(_accountant, _council);
        var add = Waiting(added, AuthorityChangeType.Add);
        InForce(_accountant, _syndicate);
        var ended = InForce(_accountant, _registrarOffice);
        var end = Waiting(ended, AuthorityChangeType.End);
        _user.UserId = Second;

        Assert.Contains("Enter the reason", await RefusalAsync(() => _service.DecideAsync(add.Id, false, " ", Token)), StringComparison.Ordinal);
        await _service.DecideAsync(add.Id, false, " Not in the paper ", Token);
        await _service.DecideAsync(end.Id, false, "Not in the paper", Token);

        Assert.Equal((AppointingAuthorityStatus.NotAdopted, null), (added.Status, added.InForceFrom));
        Assert.Equal((AuthorityChangeStatus.Rejected, "Not in the paper"), (add.Status, add.DecisionNote));
        Assert.Equal((AppointingAuthorityStatus.InForce, null), (ended.Status, ended.EndedAt));
    }

    [Fact]
    public async Task Q22_Only_the_requester_withdraws_a_change_that_waits()
    {
        var entry = InForce(_accountant, _council);
        var change = Waiting(entry, AuthorityChangeType.Add);

        _user.UserId = Second;
        Assert.Contains("Only the person who entered", await RefusalAsync(() => _service.WithdrawAsync(change.Id, "x", Token), "BR-43"), StringComparison.Ordinal);

        _user.UserId = First;
        await _service.WithdrawAsync(change.Id, " Wrong body ", Token);
        Assert.Equal((AuthorityChangeStatus.Withdrawn, First, "Wrong body", AppointingAuthorityStatus.NotAdopted),
            (change.Status, change.DecidedById, change.DecisionNote, entry.Status));
    }

    [Fact]
    public async Task BR41_A_change_whose_decision_was_corrected_is_withdrawn_and_entered_again()
    {
        var entry = InForce(_accountant, _council);
        var change = Waiting(entry, AuthorityChangeType.Add);
        _record.IsCurrent = false;
        _user.UserId = Second;

        Assert.Contains("was corrected after", await RefusalAsync(() => _service.DecideAsync(change.Id, true, null, Token)), StringComparison.Ordinal);
        Assert.Equal(AppointingAuthorityStatus.Proposed, entry.Status);
        Assert.False(Assert.Single((await _service.GetAsync(entry.Id, Token)).Changes).IsDecisionCurrent);

        _user.UserId = First;
        await _service.WithdrawAsync(change.Id, "New record", Token);
        Assert.Equal(AppointingAuthorityStatus.NotAdopted, entry.Status);
    }

    [Fact]
    public async Task Q22_An_entry_stays_in_force_until_its_end_is_confirmed()
    {
        var kept = InForce(_accountant, _syndicate);
        var entry = InForce(_accountant, _registrarOffice);

        await _service.ProposeEndAsync(entry.Id, Decision, " No longer ", Token);
        var change = Assert.Single(_changes);
        Assert.Equal((entry.Id, AuthorityChangeType.End, "No longer", AppointingAuthorityStatus.InForce),
            (change.AppointingAuthorityId, change.ChangeType, change.Reason, entry.Status));

        (change.AppointingAuthority, change.ApprovalRecord) = (entry, _record);
        entry.Changes.Add(change);
        Assert.Contains("waits for confirmation already", await RefusalAsync(() => _service.ProposeEndAsync(entry.Id, Decision, "x", Token)), StringComparison.Ordinal);

        _user.UserId = Second;
        await _service.DecideAsync(change.Id, true, null, Token);
        Assert.Equal((AppointingAuthorityStatus.Ended, _clock.Now), (entry.Status, entry.EndedAt));
        Assert.Equal(_clock.Now, kept.UpdatedAt); // the other last entry cannot end at the same moment (SR-12)
        Assert.Contains("not in force", await RefusalAsync(() => _service.ProposeEndAsync(entry.Id, Decision, "x", Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q12_The_last_body_of_an_office_is_kept_at_entry_and_at_confirmation()
    {
        var entry = InForce(_accountant, _council);
        InForce(_accountant, _syndicate, AppointmentKind.Permanent); // the other kind does not help
        Assert.Contains("last body", await RefusalAsync(() => _service.ProposeEndAsync(entry.Id, Decision, "x", Token)), StringComparison.Ordinal);

        var other = InForce(_accountant, _syndicate);
        var change = Waiting(entry, AuthorityChangeType.End);
        (other.Status, other.EndedAt) = (AppointingAuthorityStatus.Ended, _clock.Now); // ended while the change waited
        _user.UserId = Second;
        Assert.Contains("last body", await RefusalAsync(() => _service.DecideAsync(change.Id, true, null, Token)), StringComparison.Ordinal);
        Assert.Equal((AppointingAuthorityStatus.InForce, AuthorityChangeStatus.Pending), (entry.Status, change.Status));
    }

    [Fact]
    public async Task SR12_The_end_of_an_entry_that_ended_meanwhile_is_not_confirmed()
    {
        InForce(_accountant, _syndicate);
        var entry = InForce(_accountant, _council);
        var change = Waiting(entry, AuthorityChangeType.End);
        var endedAt = _clock.Now.AddHours(-1);
        (entry.Status, entry.EndedAt) = (AppointingAuthorityStatus.Ended, endedAt);
        _user.UserId = Second;

        Assert.Contains("has changed since", await RefusalAsync(() => _service.DecideAsync(change.Id, true, null, Token)), StringComparison.Ordinal);
        Assert.Equal(endedAt, entry.EndedAt);
        await _service.DecideAsync(change.Id, false, "Ended already", Token);
        Assert.Equal((AuthorityChangeStatus.Rejected, AppointingAuthorityStatus.Ended), (change.Status, entry.Status));
    }

    [Fact]
    public async Task Q21_The_entries_for_the_administrator_do_not_end_here()
    {
        InForce(_administrator, _syndicate, AppointmentKind.Permanent);
        var entry = InForce(_administrator, _registrarOffice, AppointmentKind.Permanent);

        Assert.Contains("cannot be changed here", await RefusalAsync(() => _service.ProposeEndAsync(entry.Id, Decision, "x", Token)), StringComparison.Ordinal);
        var details = await _service.GetAsync(entry.Id, Token);
        Assert.False(details.Entry.MayEnd);
        Assert.Contains("cannot be changed here", details.WhyNot, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UI38_The_list_shows_what_waits_first_and_only_the_buttons_that_work()
    {
        InForce(_accountant, _syndicate);
        var ending = InForce(_accountant, _registrarOffice);
        InForce(_registrar, _syndicate); // the only one for this office
        var ended = InForce(_accountant, _council);
        (ended.Status, ended.EndedAt) = (AppointingAuthorityStatus.Ended, _clock.Now);
        Waiting(ending, AuthorityChangeType.End);

        var list = await _service.ListAsync(1, Token);

        Assert.True(list.MayPropose);
        Assert.Equal(
            [("Accountant", "Registrar", "In force", "End", false), ("Accountant", "Syndicate", "In force", null, true),
                ("Registrar", "Syndicate", "In force", null, false), ("Accountant", "Academic Council", "Ended", null, false)],
            list.Page.Items.Select(i => (i.RoleName, i.BodyName, i.State, i.Waiting, i.MayEnd)));

        var own = await _service.GetAsync(ending.Id, Token);
        Assert.Equal((false, true), (own.MayDecide, own.MayWithdraw));
        _user.UserId = Second;
        var others = await _service.GetAsync(ending.Id, Token);
        Assert.Equal((true, false, null), (others.MayDecide, others.MayWithdraw, others.WhyNot));
    }

    [Fact]
    public async Task SR04_Seeing_the_list_is_not_enough_to_change_it()
    {
        InForce(_accountant, _syndicate);
        var entry = InForce(_accountant, _council);
        var change = Waiting(InForce(_accountant, _registrarOffice), AuthorityChangeType.Add);
        UseScope(isUniversityWide: false);
        _access.RequireForAsync(Permissions.AppointingAuthorityManage, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        var list = await _service.ListAsync(1, Token);
        Assert.False(list.MayPropose);
        Assert.All(list.Page.Items, item => Assert.False(item.MayEnd));
        var details = await _service.GetAsync(entry.Id, Token);
        Assert.Equal((false, false, false, null), (details.Entry.MayEnd, details.MayDecide, details.MayWithdraw, details.WhyNot));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetChoicesAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ProposeAsync(Request(), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ProposeEndAsync(entry.Id, Decision, "x", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.DecideAsync(change.Id, true, null, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.WithdrawAsync(change.Id, "x", Token));

        _access.RequireForAsync(Permissions.UserView, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(entry.Id, Token));
    }

    [Fact]
    public async Task Q21_The_form_offers_every_office_but_not_the_administrator()
    {
        var choices = await _service.GetChoicesAsync(Token);

        Assert.Equal([Roles.Accountant, Roles.Registrar], choices.Roles.Select(r => r.Code));
        Assert.Equal(["AC", "REG", "SYN"], choices.Bodies.Select(b => b.Code));
    }
}
