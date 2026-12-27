using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class EquivalenceServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private const int Coordinator = 7;
    private const int Chairman = 9;
    private const string Reference = "CSE-EQV-2027-0001";
    private static readonly string Stamp = Convert.ToBase64String([1]);

    private readonly List<CurriculumVersion> _versions = [];
    private readonly List<CurriculumCourse> _courses = [];
    private readonly List<CurriculumEquivalence> _tables = [];
    private readonly List<CourseEquivalence> _lines = [];
    private readonly List<AuditEntry> _auditEntries = [];
    private readonly IApprovalReferenceService _references = Substitute.For<IApprovalReferenceService>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly FakeUser _user = new(Chairman, new HeldRole(Roles.DepartmentChairman));
    private readonly AuditContext _audit = new();
    private readonly FixedClock _clock = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly EquivalenceService _service;

    public EquivalenceServiceTests()
    {
        var cse = new Program { Id = 1, DepartmentId = Cse, Department = new Department { Id = Cse, Code = "CSE" }, Code = "BSC-CSE", Name = "CSE" };
        var bba = new Program { Id = 2, DepartmentId = Bba, Department = new Department { Id = Bba, Code = "BBA" }, Code = "BBA", Name = "BBA" };
        _versions.AddRange(
        [
            Version(1, cse, 1, CurriculumStatus.Approved), Version(2, cse, 2, CurriculumStatus.Approved),
            Version(3, cse, 3, CurriculumStatus.Draft), Version(4, bba, 1, CurriculumStatus.Approved)
        ]);
        _courses.AddRange([Course(11, 1, 100, "CSE 1101"), Course(12, 1, 101, "CSE 1102"), Course(21, 2, 100, "CSE 1101"), Course(22, 2, 102, "CSE 1103")]);
        _access.MayAsync(Arg.Any<string>(), Cse, Arg.Any<CancellationToken>()).Returns(true);
        _access.RequireAnyForAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Is<int>(d => d != Cse), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentChairman]));
        _access.RequireForAsync(Arg.Any<string>(), Arg.Is<int?>(d => d != Cse), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));
        _access.FindScopeAsync(Permissions.EquivalenceEdit, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentChairman]));
        _references.RequireAsync(Reference, ApprovalTypeCodes.Equivalence, Cse, ApprovingBodyCodes.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(55);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<Func<Task>>()());
        _service = new EquivalenceService(_tables.AsRepository(), _lines.AsDraftLineRepository(), _versions.AsRepository(),
            _courses.AsDraftLineRepository(), _auditEntries.AsRepository(), _references, _access, _user, _audit, _clock, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CurriculumVersion Version(int id, Program program, int no, CurriculumStatus status) =>
        new() { Id = id, ProgramId = program.Id, Program = program, VersionNo = no, EffectiveFromYear = (short)(2017 + 3 * no), Status = status };

    private static CurriculumCourse Course(int id, int versionId, int courseId, string code) => new()
    {
        Id = id, CurriculumVersionId = versionId, CourseId = courseId, Course = new Course { Id = courseId, Code = code }, Title = code,
        Credits = 3m, YearNo = 1, SemesterNo = 1
    };

    private CurriculumEquivalence Table(EquivalenceStatus status, int? supersedesId = null, params (int Old, int? New)[] lines)
    {
        var table = new CurriculumEquivalence
        {
            Id = _tables.Count + 1, OldCurriculumVersionId = 1, OldCurriculumVersion = _versions[0], NewCurriculumVersionId = 2,
            NewCurriculumVersion = _versions[1], VersionNo = _tables.Count + 1, Status = status, SupersedesId = supersedesId,
            CreatedBy = Coordinator, RowVersion = [1]
        };
        _tables.Add(table);
        foreach (var (oldId, newId) in lines)
            _lines.Add(new CourseEquivalence
            {
                Id = _lines.Count + 1, CurriculumEquivalenceId = table.Id, OldCurriculumCourseId = oldId, NewCurriculumCourseId = newId, CreatedBy = Coordinator
            });
        return table;
    }

    [Fact]
    public async Task FRACA04_The_first_draft_proposes_the_courses_that_kept_their_code()
    {
        var id = await _service.CreateAsync(new CreateEquivalenceRequest(1, 2), Token);

        var table = _tables.Single(t => t.Id == id);
        Assert.Equal((1, null, EquivalenceStatus.Draft), (table.VersionNo, table.SupersedesId, table.Status));
        Assert.Equal((11, (int?)21), table.Lines.Select(l => (l.OldCurriculumCourseId, l.NewCurriculumCourseId)).Single());
    }

    [Fact]
    public async Task FRACA04_A_correction_copies_the_approved_table_and_names_it()
    {
        var approved = Table(EquivalenceStatus.Approved, null, (11, 22), (12, null));

        var id = await _service.CreateAsync(new CreateEquivalenceRequest(1, 2), Token);

        var draft = _tables.Single(t => t.Id == id);
        Assert.Equal((2, (int?)approved.Id), (draft.VersionNo, draft.SupersedesId));
        Assert.Equal([(11, (int?)22), (12, null)], draft.Lines.Select(l => (l.OldCurriculumCourseId, l.NewCurriculumCourseId)));
    }

    [Theory]
    [InlineData(2, 1)] // the wrong way round
    [InlineData(1, 3)] // a draft curriculum
    [InlineData(1, 4)] // another program
    public async Task FRACA04_Refuses_versions_that_do_not_fit(int oldId, int newId) =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(new CreateEquivalenceRequest(oldId, newId), Token));

    [Fact]
    public async Task FRACA04_A_pair_has_one_draft_at_a_time()
    {
        Assert.Equal((1, 2), (await _service.GetPairsAsync(Token)).Select(p => (p.OldVersionId, p.NewVersionId)).Single());
        Table(EquivalenceStatus.Draft);

        Assert.Empty(await _service.GetPairsAsync(Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(new CreateEquivalenceRequest(1, 2), Token));
    }

    [Fact]
    public async Task FRACA04_Shows_each_old_course_with_its_decision()
    {
        var table = Table(EquivalenceStatus.Draft, null, (11, 21));

        var dto = await _service.GetAsync(table.Id, Token);

        Assert.Equal([(true, "CSE 1101"), (false, null)], dto.Lines.Select(l => (l.IsDecided, l.NewCode)));
        Assert.Contains("CSE 1102", dto.OpenProblem);
        Assert.Equal((true, true, true, false), (dto.CanEdit, dto.CanApprove, dto.CanWithdraw, dto.CanCorrect));
    }

    [Fact]
    public async Task FRACA04_Saving_changes_adds_and_opens_lines()
    {
        var table = Table(EquivalenceStatus.Draft, null, (11, 21));

        await _service.SaveAsync(new SaveEquivalenceRequest(table.Id, Stamp, [new(11, 22), new(12, null)]), Token);
        Assert.Equal([(11, (int?)22), (12, null)], _lines.Select(l => (l.OldCurriculumCourseId, l.NewCurriculumCourseId)));

        await _service.SaveAsync(new SaveEquivalenceRequest(table.Id, Stamp, [new(12, null)]), Token);
        Assert.Equal(12, Assert.Single(_lines).OldCurriculumCourseId);
    }

    [Theory]
    [InlineData(21, 22)] // the old course is of the new version
    [InlineData(11, 12)] // the new course is of the old version
    public async Task FRACA04_Refuses_a_course_of_the_wrong_version(int oldId, int newId)
    {
        var table = Table(EquivalenceStatus.Draft);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(new SaveEquivalenceRequest(table.Id, Stamp, [new(oldId, newId)]), Token));
    }

    [Theory]
    [InlineData(EquivalenceStatus.Approved)]
    [InlineData(EquivalenceStatus.Superseded)]
    [InlineData(EquivalenceStatus.Withdrawn)]
    public async Task FRACA04_Only_a_draft_changes(EquivalenceStatus status)
    {
        var table = Table(status, null, (11, 21), (12, null));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(new SaveEquivalenceRequest(table.Id, Stamp, []), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(new ApproveEquivalenceRequest(table.Id, Stamp, Reference), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.WithdrawAsync(new WithdrawEquivalenceRequest(table.Id, Stamp, "Old"), Token));
        Assert.Equal(2, _lines.Count);
    }

    [Fact]
    public async Task BR41_The_Chairman_approves_with_a_reference_and_the_table_before_is_superseded()
    {
        var before = Table(EquivalenceStatus.Approved, null, (11, 22), (12, null));
        var draft = Table(EquivalenceStatus.Draft, before.Id, (11, 21), (12, null));

        await _service.ApproveAsync(new ApproveEquivalenceRequest(draft.Id, Stamp, Reference), Token);

        Assert.Equal(EquivalenceStatus.Superseded, before.Status);
        Assert.Equal((EquivalenceStatus.Approved, 55, Chairman, _clock.Now), (draft.Status, draft.ApprovalRecordId, draft.ApprovedBy, draft.ApprovedAt));
    }

    [Fact]
    public async Task FRACA04_An_open_course_stops_the_approval()
    {
        var draft = Table(EquivalenceStatus.Draft, null, (11, 21));

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(new ApproveEquivalenceRequest(draft.Id, Stamp, Reference), Token));
        Assert.Contains("CSE 1102", refused.Message);
        Assert.Equal(EquivalenceStatus.Draft, draft.Status);
    }

    [Theory]
    [InlineData("table")]
    [InlineData("line")]
    [InlineData("audit")]
    public async Task BR43_Nobody_approves_a_table_they_wrote(string part)
    {
        var draft = Table(EquivalenceStatus.Draft, null, (11, 21), (12, null));
        if (part == "table")
            draft.CreatedBy = Chairman;
        else if (part == "line")
            _lines[1].UpdatedBy = Chairman;
        else
            _auditEntries.Add(new AuditEntry { Id = 1, EntityName = "aca.CurriculumEquivalence", EntityKey = "1", UserAccountId = Chairman });

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(new ApproveEquivalenceRequest(draft.Id, Stamp, Reference), Token));
        Assert.Equal("BR-43", refused.RuleId);
    }

    [Fact]
    public async Task UI51_A_draft_is_given_up_with_a_reason()
    {
        var draft = Table(EquivalenceStatus.Draft);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.WithdrawAsync(new WithdrawEquivalenceRequest(draft.Id, Stamp, " "), Token));
        await _service.WithdrawAsync(new WithdrawEquivalenceRequest(draft.Id, Stamp, " Wrong pair "), Token);

        Assert.Equal((EquivalenceStatus.Withdrawn, "Wrong pair"), (draft.Status, _audit.Summary));
    }

    [Fact]
    public async Task SR12_Refuses_an_outdated_change_or_approval()
    {
        var draft = Table(EquivalenceStatus.Draft, null, (11, 21), (12, null));

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(new SaveEquivalenceRequest(draft.Id, "old", []), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.ApproveAsync(new ApproveEquivalenceRequest(draft.Id, "old", Reference), Token));
    }

    [Fact]
    public async Task UI39_The_list_offers_Edit_only_for_a_draft_and_only_to_who_may_change_it()
    {
        Table(EquivalenceStatus.Approved);
        Table(EquivalenceStatus.Draft);
        Assert.Equal([2], (await ItemsAsync()).Where(e => e.MayEdit).Select(e => e.Id));

        _access.FindScopeAsync(Permissions.EquivalenceEdit, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [], []));
        Assert.DoesNotContain(await ItemsAsync(), e => e.MayEdit);

        async Task<IReadOnlyList<EquivalenceListItemDto>> ItemsAsync()
        {
            var items = (await _service.SearchAsync(new EquivalenceSearchRequest(null, null, 1), Token)).Items;
            Assert.Equal(2, items.Count);
            return items;
        }
    }

    [Fact]
    public async Task SR04_Another_department_is_refused()
    {
        var draft = Table(EquivalenceStatus.Draft, null, (11, 21), (12, null));
        _versions[0].Program.DepartmentId = Bba;

        Assert.Empty((await _service.SearchAsync(new EquivalenceSearchRequest(null, null, 1), Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(draft.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CreateAsync(new CreateEquivalenceRequest(1, 2), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(new SaveEquivalenceRequest(draft.Id, Stamp, []), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ApproveAsync(new ApproveEquivalenceRequest(draft.Id, Stamp, Reference), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.WithdrawAsync(new WithdrawEquivalenceRequest(draft.Id, Stamp, "No"), Token));
    }

    [Fact]
    public async Task FRSEC05_A_Coordinator_who_is_also_acting_Chairman_edits_in_their_own_role()
    {
        var coordinator = new Role { Code = Roles.DepartmentCoordinator, ScopeType = RoleScopeType.Department };
        var chairman = new Role { Code = Roles.DepartmentChairman, ScopeType = RoleScopeType.Department };
        var view = new Permission { Code = Permissions.CurriculumView };
        var user = new FakeUser(Coordinator, new HeldRole(Roles.DepartmentCoordinator, Cse), new HeldRole(Roles.DepartmentChairman, Cse, 30));
        var access = new AccessService(new List<RolePermission>
        {
            new() { Role = coordinator, Permission = view, IsAllowed = true }, new() { Role = chairman, Permission = view, IsAllowed = true },
            new() { Role = coordinator, Permission = new Permission { Code = Permissions.EquivalenceEdit }, IsAllowed = true },
            new() { Role = chairman, Permission = new Permission { Code = Permissions.EquivalenceApprove }, IsAllowed = true }
        }.AsRepository(), user, _audit);
        var service = new EquivalenceService(_tables.AsRepository(), _lines.AsDraftLineRepository(), _versions.AsRepository(),
            _courses.AsDraftLineRepository(), _auditEntries.AsRepository(), _references, access, user, _audit, _clock, _unitOfWork);
        var draft = Table(EquivalenceStatus.Draft, null, (11, 21));

        Assert.True((await service.GetAsync(draft.Id, Token)).CanApprove); // the page is loaded before every change
        await service.SaveAsync(new SaveEquivalenceRequest(draft.Id, Stamp, [new(11, null)]), Token);
        Assert.Null(_audit.ActingAppointmentId);

        await service.WithdrawAsync(new WithdrawEquivalenceRequest(draft.Id, Stamp, "Wrong pair"), Token);
        Assert.Null(_audit.ActingAppointmentId);
    }
}
