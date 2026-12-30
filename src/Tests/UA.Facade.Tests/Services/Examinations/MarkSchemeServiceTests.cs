using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Examinations;

public class MarkSchemeServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private const int Theory = 1;
    private const int BbaTheory = 2;
    private const int Viva = 3;

    private static readonly DateOnly NextSemester = new(2027, 7, 1);

    private readonly List<Department> _departments = [new() { Id = Cse, Code = "CSE", Name = "Computer Science" }, new() { Id = Bba, Code = "BBA", Name = "Business" }];
    private readonly List<MarkScheme> _schemes = [];
    private readonly List<MarkSchemeVersion> _versions = [];
    private readonly List<Offering> _offerings = [];
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly AuditContext _auditContext = new();
    private readonly FixedClock _clock = new() { Now = new(2027, 3, 10, 9, 0, 0, TimeSpan.FromHours(6)) };
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly MarkSchemeService _service;

    public MarkSchemeServiceTests()
    {
        AddScheme(Theory, Cse, CourseType.Theory, "Theory", (MarkComponentType.Attendance, 10), (MarkComponentType.ContinuousAssessment, 30), (MarkComponentType.SemesterFinal, 60));
        AddScheme(BbaTheory, Bba, CourseType.Theory, "Theory", (MarkComponentType.SemesterFinal, 100));
        AddScheme(Viva, Cse, CourseType.VivaVoce, "Viva voce", (MarkComponentType.VivaVoce, 100));

        _access.RequireAsync(Permissions.MarkSchemeManage, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentChairman]));
        _access.RequireForAsync(Permissions.MarkSchemeManage, Bba, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("Not here."));
        _approvals.RequireAsync("CSE-PAR-2027-0001", ApprovalTypeCodes.ParameterChange, Cse, null, Arg.Any<CancellationToken>()).Returns(31);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<Func<Task>>()());
        var reference = Substitute.For<IReferenceDataService>();
        reference.GetDepartmentsAsync(Arg.Any<CancellationToken>()).Returns([new DepartmentDto(Cse, "CSE", "Computer Science"), new DepartmentDto(Bba, "BBA", "Business")]);

        var versionRepository = _versions.AsRepository();
        versionRepository.When(r => r.AddAsync(Arg.Any<MarkSchemeVersion>(), Arg.Any<CancellationToken>())).Do(call =>
        {
            var version = call.Arg<MarkSchemeVersion>();
            _schemes.Single(s => s.Id == version.MarkSchemeId).Versions.Add(version);
        });
        _service = new MarkSchemeService(_schemes.AsRepository(), versionRepository, _offerings.AsRepository(),
            new List<UserAccount> { new() { Id = 9, DisplayName = "Prof. Rahman" } }.AsRepository(), reference, _approvals, _access,
            _auditContext, _clock, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void AddScheme(int id, int departmentId, CourseType type, string name, params (MarkComponentType Type, decimal Max)[] parts)
    {
        var scheme = new MarkScheme { Id = id, DepartmentId = departmentId, Department = _departments.Single(d => d.Id == departmentId), CourseType = type, Name = name, RowVersion = [1] };
        var version = new MarkSchemeVersion { Id = id, MarkSchemeId = id, VersionNo = 1, EffectiveFrom = new DateOnly(2000, 1, 1) };
        foreach (var (part, max) in parts)
            version.Components.Add(new MarkSchemeComponent { ComponentType = part, MaxMarks = max, SortOrder = (byte)(version.Components.Count + 1) });
        scheme.Versions.Add(version);
        _versions.Add(version);
        _schemes.Add(scheme);
    }

    private Offering AddOffering(short year, byte semesterNo, int schemeId = Theory)
    {
        var offering = new Offering
        {
            Id = _offerings.Count + 1, AcademicTerm = new AcademicTerm { CalendarYear = year, SemesterNo = semesterNo },
            CurriculumCourse = new CurriculumCourse { MarkSchemeId = schemeId }, MarkSchemeVersion = _versions.Single(v => v.Id == schemeId)
        };
        _offerings.Add(offering);
        return offering;
    }

    private static MarkSchemePartDto[] TheoryParts(decimal attendance, decimal assessment, decimal final) =>
        [new("SemesterFinal", final), new("Attendance", attendance), new("ContinuousAssessment", assessment)];

    private static ChangeMarkSchemeRequest Change(
        decimal attendance = 10, decimal assessment = 40, decimal final = 50, int lastVersionNo = 1, string? referenceNo = null, int id = Theory) =>
        new(id, lastVersionNo, TheoryParts(attendance, assessment, final), referenceNo, " Department meeting ");

    private static async Task<string> RefusalAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Message;

    [Fact]
    public async Task FREXM11_A_change_is_a_new_version_from_the_next_semester()
    {
        Assert.Equal(NextSemester, await _service.ChangeAsync(Change(referenceNo: "CSE-PAR-2027-0001"), Token));

        var scheme = _schemes.Single(s => s.Id == Theory);
        Assert.Equal([10m, 30m, 60m], _versions.Single(v => v.Id == Theory).Components.Select(c => c.MaxMarks)); // the old version stays as it was
        var version = scheme.Versions.Single(v => v.VersionNo == 2);
        Assert.Equal((NextSemester, true, null, 31, "Department meeting"),
            (version.EffectiveFrom, version.IsCurrent, version.SupersedesId, version.ApprovalRecordId, version.Reason));
        Assert.Equal([(MarkComponentType.Attendance, 10m, 1), (MarkComponentType.ContinuousAssessment, 40m, 2), (MarkComponentType.SemesterFinal, 50m, 3)],
            version.Components.Select(c => (c.ComponentType, c.MaxMarks, (int)c.SortOrder)));
        Assert.Contains("SemesterFinal 60.00 changed to", _auditContext.Summary, StringComparison.Ordinal);
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>());

        var details = await _service.GetAsync(Theory, Token);
        Assert.Equal(["Upcoming", "In force"], details.Versions.Select(v => v.State));
        var listed = (await _service.ListAsync(Token)).Single(s => s.Id == Theory);
        Assert.Equal((60m, 50m), (listed.InForce[2].MaxMarks, listed.Upcoming![2].MaxMarks));
    }

    [Fact]
    public async Task SR03_Only_offerings_of_semesters_that_have_not_started_get_the_new_version()
    {
        var past = AddOffering(2026, 2);
        var running = AddOffering(2027, 1);
        var next = AddOffering(2027, 2);
        var later = AddOffering(2028, 1);
        var other = AddOffering(2027, 2, Viva);

        await _service.ChangeAsync(Change(), Token);

        Assert.Equal([1, 1, 2, 2, 1], new[] { past, running, next, later, other }.Select(o => o.MarkSchemeVersion.VersionNo));
    }

    [Fact]
    public async Task FREXM11_A_second_change_before_the_start_replaces_the_first_one()
    {
        await _service.ChangeAsync(Change(), Token);
        var offering = AddOffering(2027, 2);

        await _service.ChangeAsync(Change(final: 45, assessment: 45, lastVersionNo: 2), Token);

        var versions = _schemes.Single(s => s.Id == Theory).Versions.OrderBy(v => v.VersionNo).ToList();
        Assert.Equal([true, false, true], versions.Select(v => v.IsCurrent));
        Assert.Equal(versions[1].Id, versions[2].SupersedesId);
        Assert.Same(versions[2], offering.MarkSchemeVersion);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>()); // the replaced one goes first; the transaction saves the rest
        Assert.Equal(["Upcoming", "Replaced", "In force"], (await _service.GetAsync(Theory, Token)).Versions.Select(v => v.State));
    }

    [Fact]
    public async Task FREXM11_The_next_change_after_the_start_replaces_nothing()
    {
        await _service.ChangeAsync(Change(), Token);
        _clock.Now = new(2027, 7, 1, 9, 0, 0, TimeSpan.FromHours(6));

        Assert.Equal(new DateOnly(2028, 1, 1), await _service.ChangeAsync(Change(final: 45, assessment: 45, lastVersionNo: 2), Token));

        Assert.All(_schemes.Single(s => s.Id == Theory).Versions, v => Assert.True(v.IsCurrent));
        Assert.Equal(["Upcoming", "In force", "Past"], (await _service.GetAsync(Theory, Token)).Versions.Select(v => v.State));
    }

    [Fact]
    public async Task FREXM11_Wrong_or_unchanged_marks_are_refused()
    {
        Assert.Contains("95.00", await RefusalAsync(() => _service.ChangeAsync(Change(final: 45), Token)), StringComparison.Ordinal);
        Assert.Contains("present marks", await RefusalAsync(() => _service.ChangeAsync(Change(10, 30, 60), Token)), StringComparison.Ordinal);
        await _service.ChangeAsync(Change(), Token);
        Assert.Contains("planned already", await RefusalAsync(() => _service.ChangeAsync(Change(lastVersionNo: 2), Token)), StringComparison.Ordinal);
        Assert.Equal(2, _schemes.Single(s => s.Id == Theory).Versions.Count);
    }

    [Fact]
    public async Task SR12_A_change_on_top_of_an_unseen_version_is_refused()
    {
        await _service.ChangeAsync(Change(), Token);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.ChangeAsync(Change(final: 45, assessment: 45), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(new(Theory, Convert.ToBase64String([2]), "Theory", true), Token));
    }

    [Fact]
    public async Task SR04_A_chairman_keeps_only_the_schemes_of_the_own_department()
    {
        Assert.Equal([Theory, Viva], (await _service.ListAsync(Token)).Select(s => s.Id));
        Assert.Equal([Cse], (await _service.GetDepartmentsAsync(Token)).Select(d => d.Id));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(BbaTheory, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ChangeAsync(Change(id: BbaTheory), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(new(BbaTheory, "AQ==", "Other", true), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.AddAsync(new(Bba, "Theory", "Other", TheoryParts(10, 30, 60), null, null), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FREXM11_A_department_may_add_another_scheme_for_a_course_type()
    {
        var id = await _service.AddAsync(new(Cse, "Theory", " Theory without attendance ", [new("SemesterFinal", 70), new("ContinuousAssessment", 30)], null, " "), Token);

        var scheme = _schemes.Single(s => s.Id == id);
        var version = Assert.Single(scheme.Versions);
        Assert.Equal((Cse, CourseType.Theory, "Theory without attendance", true), (scheme.DepartmentId, scheme.CourseType, scheme.Name, scheme.IsActive));
        Assert.Equal((1, new DateOnly(2027, 1, 1), null, null), (version.VersionNo, version.EffectiveFrom, version.ApprovalRecordId, version.Reason));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("Seminar", "Seminar", "course type")]
    [InlineData("Theory", " ", "1 to 100")]
    [InlineData("Theory", "Viva voce", "already has")]
    [InlineData("VivaVoce", "Oral", "belong")]
    public async Task FREXM11_A_wrong_new_scheme_is_refused(string type, string name, string expected)
    {
        Assert.Contains(expected, await RefusalAsync(() => _service.AddAsync(new(Cse, type, name, TheoryParts(10, 30, 60), null, null), Token)), StringComparison.Ordinal);
        Assert.Equal(3, _schemes.Count);
    }

    [Fact]
    public async Task FREXM11_A_scheme_is_renamed_or_switched_off_but_its_marks_stay()
    {
        await _service.SaveAsync(new(Theory, "AQ==", " Theory, old ", false), Token);

        var scheme = _schemes.Single(s => s.Id == Theory);
        Assert.Equal(("Theory, old", false, 1), (scheme.Name, scheme.IsActive, scheme.Versions.Count));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Contains("already has", await RefusalAsync(() => _service.SaveAsync(new(Theory, "AQ==", "Viva voce", true), Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FREXM11_A_viva_has_one_part_and_nothing_to_change()
    {
        Assert.False((await _service.GetAsync(Viva, Token)).CanChangeParts);
        Assert.True((await _service.GetAsync(Theory, Token)).CanChangeParts);
    }
}
