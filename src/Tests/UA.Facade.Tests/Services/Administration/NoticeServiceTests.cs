using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Services.Administration;

public class NoticeServiceTests
{
    private const int Author = 7;
    private const int Approver = 8;

    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(Author);
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly INotificationQueue _queue = Substitute.For<INotificationQueue>();
    private readonly AuditContext _auditContext = new();
    private readonly Department _cse = new() { Id = 2, Code = "CSE", Name = "Computer Science" };
    private readonly List<Notice> _notices = [];
    private readonly List<NoticeVersion> _versions = [];
    private readonly List<UserAccount> _accounts;
    private readonly List<UserRole> _userRoles = [];
    private readonly List<Notification> _notifications = [];
    private readonly List<FacultyMember> _teachers = [];
    private readonly List<Student> _students = [];
    private readonly NoticeService _service;
    private readonly NoticeBoardService _board;
    private readonly NoticeDeliveryService _delivery;

    public NoticeServiceTests()
    {
        _accounts = [Account(Author, "Rahim"), Account(Approver, "Prof. Rahman")];
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<Func<Task>>()());
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(true, [], []));
        _access.IsAllowedAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(true);
        var reference = Substitute.For<IReferenceDataService>();
        reference.GetDepartmentsAsync(Arg.Any<CancellationToken>()).Returns([new DepartmentDto(2, "CSE", "Computer Science"), new DepartmentDto(3, "BBA", "Business")]);
        _queue.EnqueueAsync(Arg.Any<UserAccount>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>(),
            Arg.Any<VerificationPurpose?>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            _notifications.Add(new Notification
            {
                RecipientId = call.Arg<UserAccount>().Id, EventKey = call.ArgAt<string>(2),
                NotificationEvent = new NotificationEvent { Code = call.ArgAt<string>(1) }
            });
            return true;
        });
        _delivery = new NoticeDeliveryService(_versions.AsRepository(), _accounts.AsRepository(), _userRoles.AsRepository(),
            new List<ActingAppointment>().AsRepository(), _notifications.AsRepository(), _teachers.AsRepository(), _students.AsRepository(), _queue, _unitOfWork, _clock);
        _service = new NoticeService(_notices.AsRepository(), _versions.AsRepository(), _accounts.AsRepository(), reference, _delivery, _unitOfWork,
            _access, _user, _auditContext, _clock);
        _board = new NoticeBoardService(_versions.AsRepository(), _teachers.AsRepository(), _students.AsRepository(), _user, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static UserAccount Account(int id, string name) => new() { Id = id, DisplayName = name, Status = UserAccountStatus.Active };

    private NoticeVersion Existing(NoticeStatus status, bool isPublic = false, int? departmentId = null, Notice? notice = null)
    {
        if (notice is null)
        {
            notice = new Notice { Id = _notices.Count + 1 };
            _notices.Add(notice);
        }

        var version = new NoticeVersion
        {
            Id = _versions.Count + 1, NoticeId = notice.Id, Notice = notice, VersionNo = notice.Versions.Count + 1, Title = "Holiday",
            Body = "Closed.", Status = status, IsPublic = isPublic, DepartmentId = departmentId, Department = departmentId == 2 ? _cse : null,
            CreatedBy = Author, RowVersion = [1], PublishedAt = status is NoticeStatus.Published or NoticeStatus.Replaced ? _clock.Now : null
        };
        notice.Versions.Add(version);
        _versions.Add(version);
        return version;
    }

    private static SaveNoticeRequest Request(NoticeVersion? latest = null, bool isPublic = false, bool submit = true) => new(
        latest?.NoticeId, latest?.Id, latest is null ? null : Convert.ToBase64String(latest.RowVersion), " ছুটির নোটিশ ", " Closed on Friday. ", null, isPublic, null, submit);

    private static async Task<BusinessRuleException> RefusalAsync(Func<Task> action) => await Assert.ThrowsAsync<BusinessRuleException>(action);

    [Fact]
    public async Task UI26_The_dashboard_lists_only_what_this_user_can_decide()
    {
        var university = new AccessScopeDto(true, [], []);
        var ownDepartment = new AccessScopeDto(false, [2], []);
        _user.UserId = Approver;
        AddWaiting(1, Author, departmentId: null);
        AddWaiting(2, Author, departmentId: 2);
        AddWaiting(3, Approver, departmentId: 2); // the own text (BR-43)
        AddWaiting(4, Author, departmentId: 2, NoticeStatus.Draft);
        AddWaiting(5, Author, departmentId: 2).WithdrawnAt = _clock.Now;
        AddWaiting(6, Author, departmentId: 3);
        var wider = AddWaiting(7, Author, departmentId: 2).Versions.Single(); // it would replace a notice for the whole university
        wider.VersionNo = 2;
        wider.Notice.Versions.Add(new NoticeVersion { Id = 70, NoticeId = 7, Notice = wider.Notice, VersionNo = 1, Status = NoticeStatus.Published });

        Assert.Equal([1, 2, 6, 7], await WaitingAsync(approve: university, open: university));
        Assert.Equal([2], await WaitingAsync(approve: ownDepartment, open: university));
        Assert.Equal([2], await WaitingAsync(approve: university, open: ownDepartment));
        Assert.Null(await WaitingAsync(approve: new AccessScopeDto(false, [], []), open: university)); // approves no notices

        async Task<IEnumerable<int>?> WaitingAsync(AccessScopeDto approve, AccessScopeDto open)
        {
            _access.FindScopeAsync(Permissions.NoticeApprove, Arg.Any<CancellationToken>()).Returns(approve);
            _access.FindScopeAsync(Permissions.NoticeEdit, Arg.Any<CancellationToken>()).Returns(open);
            return (await _service.ListWaitingAsync(Token))?.Select(n => n.Id);
        }
    }

    private Notice AddWaiting(int id, int author, int? departmentId, NoticeStatus status = NoticeStatus.PendingApproval)
    {
        var notice = new Notice { Id = id };
        var version = new NoticeVersion
        {
            Id = id, NoticeId = id, Notice = notice, VersionNo = 1, Title = $"Notice {id}", DepartmentId = departmentId, Status = status, CreatedBy = author, CreatedAt = _clock.Now
        };
        notice.Versions.Add(version);
        _notices.Add(notice);
        _versions.Add(version);
        return notice;
    }

    [Theory]
    [InlineData(false, true, NoticeStatus.Published)]
    [InlineData(true, true, NoticeStatus.PendingApproval)]
    [InlineData(true, false, NoticeStatus.Draft)]
    public async Task FRSEC10_A_notice_is_published_sent_for_approval_or_kept_as_a_draft(bool isPublic, bool submit, NoticeStatus expected)
    {
        await _service.SaveAsync(Request(isPublic: isPublic, submit: submit), Token);

        var version = Assert.Single(Assert.Single(_notices).Versions);
        Assert.Equal(("ছুটির নোটিশ", "Closed on Friday.", 1, expected), (version.Title, version.Body, version.VersionNo, version.Status));
        Assert.Equal(expected == NoticeStatus.Published ? _clock.Now : null, version.PublishedAt);
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Token);
    }

    [Fact]
    public async Task BR43_Another_person_approves_a_public_notice()
    {
        var version = Existing(NoticeStatus.PendingApproval, isPublic: true);
        var approval = new NoticeDecision(1, version.Id, Approve: true, null);

        Assert.False((await _service.GetAsync(1, Token)).MayDecide);
        Assert.Equal("BR-43", (await RefusalAsync(() => _service.DecideAsync(approval, Token))).RuleId);
        Assert.Equal(NoticeStatus.PendingApproval, version.Status);

        _user.UserId = Approver;
        Assert.True((await _service.GetAsync(1, Token)).MayDecide);
        await _service.DecideAsync(approval, Token);

        Assert.Equal((NoticeStatus.Published, Approver, _clock.Now, _clock.Now), (version.Status, version.DecidedBy, version.DecidedAt, version.PublishedAt));
        await RefusalAsync(() => _service.DecideAsync(approval, Token)); // decided already
    }

    [Fact]
    public async Task FRSEC10_A_rejection_needs_a_note_and_an_expired_notice_is_not_approved()
    {
        var version = Existing(NoticeStatus.PendingApproval, isPublic: true);
        version.ExpiresOn = _clock.Today.AddDays(-1);
        _user.UserId = Approver;

        Assert.Contains("has passed", (await RefusalAsync(() => _service.DecideAsync(new NoticeDecision(1, 1, true, null), Token))).Message, StringComparison.Ordinal);
        Assert.Contains("reason is missing", (await RefusalAsync(() => _service.DecideAsync(new NoticeDecision(1, 1, false, " "), Token))).Message, StringComparison.Ordinal);

        await _service.DecideAsync(new NoticeDecision(1, 1, false, " Wrong date "), Token);
        Assert.Equal((NoticeStatus.Rejected, "Wrong date", null), (version.Status, version.DecisionNote, version.PublishedAt));
    }

    [Fact]
    public async Task FRSEC10_A_change_is_a_new_version_and_the_old_one_stays_until_it_is_published()
    {
        var first = Existing(NoticeStatus.Published);

        await _service.SaveAsync(Request(first, submit: false), Token);
        var second = first.Notice.Versions.Last();
        Assert.Equal((2, NoticeStatus.Draft, NoticeStatus.Published), (second.VersionNo, second.Status, first.Status));

        (second.Id, second.CreatedBy, second.RowVersion) = (2, Author, [2]);
        await _service.SaveAsync(Request(first) with { LatestVersionId = 2, RowVersion = Convert.ToBase64String([2]) }, Token);
        Assert.Equal((NoticeStatus.Published, NoticeStatus.Replaced, 2), (second.Status, first.Status, first.Notice.Versions.Count));
        Assert.Equal("Closed.", first.Body);
    }

    [Fact]
    public async Task SR12_A_change_by_someone_else_in_the_meantime_is_not_overwritten()
    {
        var seen = Existing(NoticeStatus.Draft);
        var request = Request(seen);
        seen.RowVersion = [9];
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(request, Token));

        Existing(NoticeStatus.Draft, notice: seen.Notice);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(Request(seen), Token));
        Assert.Equal("Holiday", seen.Title);
    }

    [Fact]
    public async Task FRSEC10_A_withdrawn_notice_is_not_shown_changed_or_approved()
    {
        var version = Existing(NoticeStatus.Published);
        await _service.WithdrawAsync(1, " Wrong department ", Token);

        Assert.Equal((_clock.Now, "Wrong department"), (version.Notice.WithdrawnAt, _auditContext.Summary));
        await RefusalAsync(() => _service.WithdrawAsync(1, "x", Token));
        await RefusalAsync(() => _service.SaveAsync(Request(version), Token));
        await RefusalAsync(() => _service.DecideAsync(new NoticeDecision(1, 1, true, null), Token));
        Assert.Empty((await _board.ListAsync(1, Token)).Items);
        Assert.Equal("Withdrawn", Assert.Single((await _service.ListAsync("Withdrawn", 1, Token)).Items).Status);
        Assert.Empty((await _service.ListAsync("Published", 1, Token)).Items);
    }

    [Fact]
    public async Task UI39_The_list_offers_Edit_only_for_a_notice_that_can_be_changed_now()
    {
        Existing(NoticeStatus.Published);
        Existing(NoticeStatus.PendingApproval, isPublic: true);
        Existing(NoticeStatus.Draft);
        Existing(NoticeStatus.Published).Notice.WithdrawnAt = _clock.Now;
        Assert.Equal([1, 3], await EditableAsync());

        _user.UserId = Approver; // the draft belongs to the author
        Assert.Equal([1], await EditableAsync());

        async Task<IEnumerable<int>> EditableAsync()
        {
            var items = (await _service.ListAsync(null, 1, Token)).Items;
            Assert.Equal(4, items.Count);
            return items.Where(n => n.MayEdit).Select(n => n.Id).Order();
        }
    }

    [Fact]
    public async Task SR04_Writers_and_approvers_reach_only_their_department()
    {
        var version = Existing(NoticeStatus.PendingApproval, isPublic: true, departmentId: 2);
        Existing(NoticeStatus.Published);
        _user.UserId = Approver;
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [3], []));
        _access.RequireForAsync(Arg.Any<string>(), Arg.Is<int?>(id => id != 3), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        Assert.Empty((await _service.ListAsync(null, 1, Token)).Items);
        Assert.Equal((false, 3), ((await _service.GetAudienceAsync(Token)).ForUniversity, Assert.Single((await _service.GetAudienceAsync(Token)).Departments).Id));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(Request(), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(Request(version) with { DepartmentId = 3 }, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.DecideAsync(new NoticeDecision(1, 1, true, null), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.WithdrawAsync(1, "x", Token));
        Assert.Equal(NoticeStatus.PendingApproval, version.Status);
    }

    [Fact]
    public async Task SR04_A_department_does_not_replace_or_remove_what_the_university_published()
    {
        var published = Existing(NoticeStatus.Published);
        var rejected = Existing(NoticeStatus.Rejected, isPublic: true, departmentId: 2, notice: published.Notice);
        _user.UserId = Approver;
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [2], []));
        _access.RequireForAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        Assert.Empty((await _service.ListAsync(null, 1, Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(Request(rejected) with { DepartmentId = 2 }, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.WithdrawAsync(1, "x", Token));
        rejected.Status = NoticeStatus.PendingApproval;
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.DecideAsync(new NoticeDecision(1, rejected.Id, true, null), Token));
        Assert.Equal((NoticeStatus.Published, null), (published.Status, published.Notice.WithdrawnAt));

        // An older version for other readers is not shown either.
        published.Status = NoticeStatus.Replaced;
        rejected.Status = NoticeStatus.Published;
        Assert.Equal(rejected.Id, Assert.Single((await _service.GetAsync(1, Token)).Versions).Id);
    }

    [Fact]
    public async Task SR15_The_progress_of_the_messages_is_shown()
    {
        Existing(NoticeStatus.Published);
        Assert.Equal(new NoticeDeliveryDto(0, 2, true), (await _service.GetAsync(1, Token)).Delivery);

        await _queue.EnqueueAsync(_accounts[0], NotificationEventCodes.NoticePublished, "Notice:1:v1", new Dictionary<string, string>(), null, Token);
        var half = (await _service.GetAsync(1, Token)).Delivery!;
        Assert.Equal((1, 2, true, 50), (half.Reached, half.Total, half.IsRunning, half.Percentage));

        await _delivery.DeliverAsync(Token);
        Assert.Equal(new NoticeDeliveryDto(2, 2, false), (await _service.GetAsync(1, Token)).Delivery);
    }

    [Fact]
    public async Task FRSEC10_Readers_see_the_university_their_departments_and_public_notices()
    {
        Existing(NoticeStatus.Published);
        Existing(NoticeStatus.Published, departmentId: 2);
        Existing(NoticeStatus.Published, departmentId: 3);
        Existing(NoticeStatus.Published, isPublic: true, departmentId: 3);
        Existing(NoticeStatus.PendingApproval, isPublic: true);

        async Task<string> SeenAsync() => string.Join(',', (await _board.ListAsync(1, Token)).Items.Select(n => n.Id).Order());

        _user.HeldRoles = [new HeldRole(Roles.DepartmentCoordinator, 2)];
        Assert.Equal("1,2,4", await SeenAsync());
        await Assert.ThrowsAsync<NotFoundException>(() => _board.GetAsync(3, Token));

        _user.UserId = null;
        _user.HeldRoles = [];
        Assert.Equal("4", await SeenAsync());
        await Assert.ThrowsAsync<NotFoundException>(() => _board.GetAsync(1, Token));
    }

    [Fact]
    public async Task FRSEC10_Each_reader_gets_one_message_per_published_version()
    {
        _accounts.Add(new UserAccount { Id = 9, Status = UserAccountStatus.Deactivated });
        _accounts.Add(new UserAccount { Id = 10, Status = UserAccountStatus.Active, CreatedAt = _clock.Now.AddMinutes(1) }); // newer than the notice
        Existing(NoticeStatus.Published);

        Assert.Equal(2, await _delivery.DeliverAsync(Token));
        Assert.Equal(0, await _delivery.DeliverAsync(Token));
        Assert.Equal([(Author, "Notice:1:v1"), (Approver, "Notice:1:v1")], _notifications.Select(n => (n.RecipientId, n.EventKey)));
        await _queue.Received(2).EnqueueAsync(Arg.Any<UserAccount>(), NotificationEventCodes.NoticePublished, "Notice:1:v1",
            Arg.Is<IReadOnlyDictionary<string, string>>(v => v["NoticeTitle"] == "Holiday" && v["NoticeText"] == "Closed."), null, Token);
    }

    [Theory]
    [InlineData(2, true, EmployeeStatus.Active, true)]
    [InlineData(2, true, EmployeeStatus.OnLeave, true)]
    [InlineData(2, true, EmployeeStatus.Left, false)]
    [InlineData(2, false, EmployeeStatus.Active, false)] // teaches no longer
    [InlineData(3, true, EmployeeStatus.Active, false)] // another department
    public async Task FRSEC10_A_department_notice_reaches_the_teachers_of_the_department(
        int departmentId, bool isActive, EmployeeStatus status, bool reached)
    {
        Existing(NoticeStatus.Published, departmentId: 2);
        _teachers.Add(new FacultyMember
        {
            Id = 1, DepartmentId = departmentId, IsActive = isActive, Employee = new Employee { UserAccountId = Author, Status = status }
        });
        _user.HeldRoles = [new HeldRole(Roles.Teacher)];

        Assert.Equal(reached ? 1 : 0, await _delivery.DeliverAsync(Token));
        Assert.Equal(reached ? [Author] : [], _notifications.Select(n => n.RecipientId));
        Assert.Equal(reached ? 1 : 0, (await _board.ListAsync(1, Token)).TotalCount);
    }

    [Theory]
    [InlineData(2, StudentStatus.Active, true)]
    [InlineData(2, StudentStatus.AwaitingReadmission, true)]
    [InlineData(2, StudentStatus.Suspended, true)]
    [InlineData(2, StudentStatus.Withdrawn, false)]
    [InlineData(2, StudentStatus.Graduated, false)]
    [InlineData(3, StudentStatus.Active, false)] // another department
    public async Task FRSEC10_A_department_notice_reaches_the_students_of_the_department(int departmentId, StudentStatus status, bool reached)
    {
        Existing(NoticeStatus.Published, departmentId: 2);
        _students.Add(new Student
        {
            StudentId = "27101001", UserAccountId = Author, Status = status, EarlierReadmissions = 0, Gender = Gender.Female,
            Section = new Section { Batch = new Batch { Program = new Program { DepartmentId = departmentId } } }
        });
        _user.HeldRoles = [new HeldRole(Roles.Student)];

        Assert.Equal(reached ? 1 : 0, await _delivery.DeliverAsync(Token));
        Assert.Equal(reached ? [Author] : [], _notifications.Select(n => n.RecipientId));
        Assert.Equal(reached ? 1 : 0, (await _board.ListAsync(1, Token)).TotalCount);
    }

    [Fact]
    public async Task FRSEC10_A_department_notice_goes_to_its_people_and_an_old_one_to_nobody()
    {
        _userRoles.Add(new UserRole { UserAccountId = Approver, DepartmentId = 2, StartDate = _clock.Today });
        _userRoles.Add(new UserRole { UserAccountId = Author, DepartmentId = 3, StartDate = _clock.Today });
        Existing(NoticeStatus.Published).PublishedAt = _clock.Now.AddDays(-8);
        Existing(NoticeStatus.Published, departmentId: 2);

        Assert.Equal(1, await _delivery.DeliverAsync(Token));
        Assert.Equal((Approver, "Notice:2:v1"), (_notifications.Single().RecipientId, _notifications.Single().EventKey));
        Assert.Equal(0, await _delivery.DeliverAsync(Token));
    }
}
