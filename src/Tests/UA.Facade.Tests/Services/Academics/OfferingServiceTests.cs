using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class OfferingServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private const int Spring = 5;
    private const int Autumn = 6;
    private const int Past = 4;

    private static readonly DateTimeOffset Published = new(2025, 12, 1, 9, 0, 0, TimeSpan.FromHours(6));

    private readonly List<Offering> _offerings = [];
    private readonly List<AcademicTerm> _terms =
    [
        new() { Id = Past, CalendarYear = 2026, SemesterNo = 1, PublishedAt = Published }, new() { Id = Spring, CalendarYear = 2027, SemesterNo = 1, PublishedAt = Published },
        new() { Id = Autumn, CalendarYear = 2027, SemesterNo = 2, PublishedAt = Published }
    ];

    private readonly List<Batch> _batches = [];
    private readonly List<CurriculumCourse> _courses = [];
    private readonly MarkScheme _scheme = new() { Id = 1, Name = "Theory" };
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly AuditContext _auditContext = new();
    private readonly FixedClock _clock = new() { Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.FromHours(6)) };
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly OfferingService _service;

    public OfferingServiceTests()
    {
        _scheme.Versions.Add(new MarkSchemeVersion { Id = 1, MarkScheme = _scheme, VersionNo = 1, EffectiveFrom = new DateOnly(2000, 1, 1) });
        _scheme.Versions.Add(new MarkSchemeVersion { Id = 2, MarkScheme = _scheme, VersionNo = 2, EffectiveFrom = new DateOnly(2027, 7, 1) });
        AddBatch(1, Cse, "BSC-CSE", 2027, 11, "A", "B"); // Year 1 in 2027
        AddBatch(2, Cse, "BSC-CSE", 2024, 10, "A"); // Year 4 in 2027
        AddBatch(3, Bba, "BBA", 2027, 21, "A");
        AddCourse(101, 11, "CSE-101", 1, 1);
        AddCourse(102, 11, "CSE-102", 1, 1);
        AddCourse(103, 11, "CSE-103", 1, 2);
        AddCourse(400, 10, "CSE-400", 4, 1, duration: 2);
        AddCourse(201, 21, "BBA-101", 1, 1);
        Allow(Permissions.OfferingView, Cse);
        Allow(Permissions.OfferingManage, Cse);
        _access.MayAsync(Permissions.OfferingManage, Cse, Arg.Any<CancellationToken>()).Returns(true);
        _access.FindScopeAsync(Permissions.OfferingManage, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentCoordinator]));
        _service = new OfferingService(_offerings.AsRepository(), _terms.AsRepository(), _batches.AsRepository(), _courses.AsRepository(), NoRegistrations.Book(_clock),
            NoRegistrations.Routine(_clock), _access, _auditContext, _clock, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void Allow(string permission, int departmentId) =>
        _access.RequireAsync(permission, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [departmentId], [Roles.DepartmentCoordinator]));

    private void AddBatch(int id, int departmentId, string program, short year, int curriculum, params string[] sections)
    {
        var batch = new Batch
        {
            Id = id, AdmissionYear = year, CurriculumVersionId = curriculum,
            Program = new Program { DepartmentId = departmentId, Code = program, Department = new Department { Id = departmentId, Code = program[^3..] } }
        };
        foreach (var name in sections)
            batch.Sections.Add(new Section { Id = id * 10 + batch.Sections.Count, Batch = batch, BatchId = id, Name = name, RollFrom = (short)(batch.Sections.Count * 40 + 1) });
        _batches.Add(batch);
    }

    private void AddCourse(int id, int curriculum, string code, byte year, byte semester, byte duration = 1) => _courses.Add(new CurriculumCourse
    {
        Id = id, CurriculumVersionId = curriculum, Course = new Course { Code = code }, Title = code, YearNo = year, SemesterNo = semester,
        DurationSemesters = duration, Credits = 3, MarkScheme = _scheme, MarkSchemeId = 1
    });

    /// <summary>What the database fills in when the offerings are read again.</summary>
    private void Load()
    {
        foreach (var offering in _offerings)
        {
            offering.AcademicTerm = _terms.Single(t => t.Id == offering.AcademicTermId);
            offering.Section = _batches.SelectMany(b => b.Sections).Single(s => s.Id == offering.SectionId);
            offering.CurriculumCourse = _courses.Single(c => c.Id == offering.CurriculumCourseId);
            offering.MarkSchemeVersion = _scheme.Versions.Single(v => v.Id == offering.MarkSchemeVersionId);
        }
    }

    private IEnumerable<(int Section, int Course)> Offered(int termId) =>
        _offerings.Where(o => o.AcademicTermId == termId).Select(o => (o.SectionId, o.CurriculumCourseId)).Order();

    private static async Task<string> RefusalAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Message;

    [Fact]
    public async Task FRACA07_Every_section_gets_the_courses_of_its_curriculum()
    {
        Assert.Equal(5, await _service.GenerateAsync(Spring, Token));

        Assert.Equal([(10, 101), (10, 102), (11, 101), (11, 102), (20, 400)], Offered(Spring)); // nothing for BBA
        Assert.All(_offerings, o => Assert.Equal((OfferingStatus.Active, 1), (o.Status, o.MarkSchemeVersionId)));
        Assert.NotNull(_auditContext.Summary);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FREXM17_FREXM11_The_next_semester_continues_a_thesis_and_takes_the_new_mark_scheme()
    {
        await _service.GenerateAsync(Autumn, Token);

        Assert.Equal([(10, 103), (11, 103), (20, 400)], Offered(Autumn));
        Assert.All(_offerings, o => Assert.Equal(2, o.MarkSchemeVersionId));
    }

    [Fact]
    public async Task FRACA07_A_second_run_adds_only_what_is_missing_and_keeps_manual_changes()
    {
        await _service.GenerateAsync(Spring, Token);
        Load();
        var cancelled = _offerings.Single(o => o.SectionId == 10 && o.CurriculumCourseId == 101);
        await _service.CancelAsync(cancelled.Id, "", " Not needed ", Token);
        _offerings.RemoveAll(o => o.SectionId == 20);

        Assert.Equal([(2, 2, 4, 0), (1, 1, 0, 1)], (await _service.GetPlanAsync(Spring, Token)).Select(p => (p.Sections, p.Courses, p.Existing, p.ToAdd)));
        Assert.Equal(1, await _service.GenerateAsync(Spring, Token));
        Assert.Equal((OfferingStatus.Cancelled, "Not needed"), (cancelled.Status, cancelled.CancellationReason));
        Assert.Contains("already", await RefusalAsync(() => _service.GenerateAsync(Spring, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRACA07_Why_a_batch_gets_nothing_is_explained()
    {
        _scheme.Versions.Clear();
        _batches.RemoveAll(b => b.Id == 2);

        Assert.Contains("no version in force", (await _service.GetPlanAsync(Spring, Token)).Single().Problem, StringComparison.Ordinal);
        Assert.Contains("no version in force", await RefusalAsync(() => _service.GenerateAsync(Spring, Token)), StringComparison.Ordinal);
        _courses.Clear();
        Assert.Contains("no course", (await _service.GetPlanAsync(Spring, Token)).Single().Problem, StringComparison.Ordinal);
        _batches.Clear();
        Assert.Contains("No batch", await RefusalAsync(() => _service.GenerateAsync(Spring, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRACA07_A_course_of_another_semester_can_be_added_by_hand()
    {
        await _service.GenerateAsync(Spring, Token);
        var options = await _service.GetOptionsAsync(Spring, 10, Token);
        Assert.Equal([10, 11, 20], options.Sections.Select(s => s.Id).Order());
        Assert.Equal(103, Assert.Single(options.Courses).Id);

        var id = await _service.AddAsync(Spring, 10, 103, Token);
        Assert.Equal((10, 103, 1), (_offerings.Last().SectionId, _offerings.Last().CurriculumCourseId, _offerings.Last().MarkSchemeVersionId));
        Assert.Equal(_offerings.Last().Id, id);
        Assert.Contains("already", await RefusalAsync(() => _service.AddAsync(Spring, 10, 103, Token)), StringComparison.Ordinal);
        Assert.Contains("not in the curriculum", await RefusalAsync(() => _service.AddAsync(Spring, 10, 400, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRACA07_A_cancelled_offering_needs_a_reason_and_can_be_set_active_again()
    {
        await _service.GenerateAsync(Spring, Token);
        Load();
        var offering = _offerings[0];

        Assert.Contains("reason", await RefusalAsync(() => _service.CancelAsync(offering.Id, "", " ", Token)), StringComparison.Ordinal);
        await RefusalAsync(() => _service.RestoreAsync(offering.Id, "", Token));
        await _service.CancelAsync(offering.Id, "", "No teacher", Token);
        await RefusalAsync(() => _service.CancelAsync(offering.Id, "", "Again", Token));
        Assert.Equal(("Cancelled", "No teacher", true), Shown(await _service.GetAsync(offering.Id, Token)));

        await _service.RestoreAsync(offering.Id, "", Token);
        Assert.Equal(("Active", null, true), Shown(await _service.GetAsync(offering.Id, Token)));

        static (string, string?, bool) Shown(OfferingDto dto) => (dto.Status, dto.CancellationReason, dto.CanChange);
    }

    [Fact]
    public async Task SR12_A_change_by_someone_else_in_the_meantime_is_not_overwritten()
    {
        await _service.GenerateAsync(Spring, Token);
        Load();
        _offerings[0].RowVersion = [7];

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.CancelAsync(_offerings[0].Id, "", "No teacher", Token));
    }

    [Fact]
    public async Task BR42_The_offerings_of_a_past_semester_do_not_change()
    {
        _offerings.Add(new Offering { Id = 9, AcademicTermId = Past, SectionId = 20, CurriculumCourseId = 400, MarkSchemeVersionId = 1 });
        Load();

        await RefusalAsync(() => _service.GenerateAsync(Past, Token));
        await RefusalAsync(() => _service.GetPlanAsync(Past, Token));
        await RefusalAsync(() => _service.AddAsync(Past, 20, 400, Token));
        await RefusalAsync(() => _service.CancelAsync(9, "", "Late", Token));
        await RefusalAsync(() => _service.RestoreAsync(9, "", Token));
        Assert.False((await _service.GetAsync(9, Token)).CanChange);
        Assert.Equal([(Autumn, false, true), (Spring, false, true), (Past, false, false)],
            (await _service.GetTermsAsync(Token)).Select(t => (t.Id, t.IsPresent, t.IsOpen)));
    }

    [Fact]
    public async Task FRACA05_A_semester_that_is_not_published_yet_has_no_offerings()
    {
        _terms.Single(t => t.Id == Autumn).PublishedAt = null;

        Assert.Equal([Spring, Past], (await _service.GetTermsAsync(Token)).Select(t => t.Id));
        Assert.Contains("not published", await RefusalAsync(() => _service.GetPlanAsync(Autumn, Token)), StringComparison.Ordinal);
        await RefusalAsync(() => _service.GenerateAsync(Autumn, Token));
        await RefusalAsync(() => _service.GetOptionsAsync(Autumn, null, Token));
        await RefusalAsync(() => _service.AddAsync(Autumn, 10, 103, Token));
        Assert.Empty(_offerings);
    }

    [Fact]
    public async Task SR04_A_department_sees_and_changes_only_its_own_offerings()
    {
        await _service.GenerateAsync(Spring, Token);
        Load();
        var cse = _offerings[0].Id;
        Allow(Permissions.OfferingView, Bba);
        Allow(Permissions.OfferingManage, Bba);
        _access.RequireForAsync(Permissions.OfferingManage, Cse, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));

        Assert.Empty((await _service.SearchAsync(new OfferingSearchRequest(Spring, null, null, null, null, 1), Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(cse, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CancelAsync(cse, "", "No", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RestoreAsync(cse, "", Token));
        await RefusalAsync(() => _service.AddAsync(Spring, 10, 103, Token));
        Assert.Equal(1, await _service.GenerateAsync(Spring, Token));
        Assert.Equal((30, 201), Offered(Spring).Last());
    }

    [Fact]
    public async Task FRACA07_The_list_filters_by_batch_course_and_status()
    {
        await _service.GenerateAsync(Spring, Token);
        Load();
        _offerings[0].Status = OfferingStatus.Cancelled;

        Assert.Equal(5, await CountAsync(new OfferingSearchRequest(Spring, null, null, null, null, 1)));
        Assert.Equal(1, await CountAsync(new OfferingSearchRequest(Spring, Cse, 2024, null, null, 1)));
        Assert.Equal(2, await CountAsync(new OfferingSearchRequest(Spring, null, null, " CSE-102 ", null, 1)));
        Assert.Equal(1, await CountAsync(new OfferingSearchRequest(Spring, null, null, null, "Cancelled", 1)));
        Assert.Equal(0, await CountAsync(new OfferingSearchRequest(Autumn, null, null, null, null, 1)));

        async Task<int> CountAsync(OfferingSearchRequest request) => (await _service.SearchAsync(request, Token)).TotalCount;
    }

    [Fact]
    public async Task UI39_The_list_offers_a_change_only_to_the_own_department_and_until_the_semester_ends()
    {
        await _service.GenerateAsync(Spring, Token);
        Load();
        Assert.All(await ItemsAsync(), o => Assert.True(o.CanChange));

        _access.FindScopeAsync(Permissions.OfferingManage, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], [Roles.DepartmentCoordinator]));
        Assert.All(await ItemsAsync(), o => Assert.False(o.CanChange));

        _access.FindScopeAsync(Permissions.OfferingManage, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentCoordinator]));
        _clock.Now = new(2027, 7, 1, 9, 0, 0, TimeSpan.FromHours(6));
        Assert.All(await ItemsAsync(), o => Assert.False(o.CanChange));

        async Task<IReadOnlyList<OfferingListItemDto>> ItemsAsync()
        {
            var items = (await _service.SearchAsync(new OfferingSearchRequest(Spring, null, null, null, null, 1), Token)).Items;
            Assert.Equal(5, items.Count);
            return items;
        }
    }
}
