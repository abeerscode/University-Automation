using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class OutcomeServiceTests
{
    private const int Cse = 1;
    private static readonly byte[] Stamp = [1];
    private static readonly string StampText = Convert.ToBase64String(Stamp);

    private readonly List<CurriculumVersion> _versions = [];
    private readonly List<CurriculumCourse> _lines = [];
    private readonly List<ProgramObjective> _objectives = [];
    private readonly List<ProgramOutcome> _programOutcomes = [];
    private readonly List<CourseOutcome> _courseOutcomes = [];
    private readonly List<CourseOutcomeMap> _maps = [];
    private readonly IRepository<CurriculumVersion> _versionRepository;
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AuditContext _audit = new();
    private readonly OutcomeService _service;

    public OutcomeServiceTests()
    {
        _access.MayAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _versionRepository = _versions.AsRepository();
        _service = new OutcomeService(
            _versionRepository, _lines.AsRepository(), _objectives.AsDraftLineRepository(), _programOutcomes.AsDraftLineRepository(),
            _courseOutcomes.AsDraftLineRepository(), _maps.AsDraftLineRepository(), _access, _audit, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(CurriculumStatus.Draft)]
    [InlineData(CurriculumStatus.Approved)]
    public async Task FRACA03_Objectives_and_program_outcomes_are_stored_in_a_draft_and_after_the_approval(CurriculumStatus status)
    {
        var version = Version(1, status);

        await _service.SaveObjectiveAsync(new SaveObjectiveRequest(version.Id, StampText, null, 1, " Lead teams. "), Token);
        await _service.SaveProgramOutcomeAsync(new SaveProgramOutcomeRequest(version.Id, StampText, null, 1, "Engineering knowledge", " "), Token);

        var objective = Assert.Single(_objectives);
        Assert.Equal((version.Id, (byte)1, "Lead teams."), (objective.CurriculumVersionId, objective.ObjectiveNo, objective.Description));
        var outcome = Assert.Single(_programOutcomes);
        Assert.Equal((version.Id, "Engineering knowledge", (string?)null), (outcome.CurriculumVersionId, outcome.Title, outcome.Description));
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
        _versionRepository.Received(2).Update(version); // SR-12: the version carries the RowVersion
    }

    [Fact]
    public async Task FRACA03_A_number_is_used_once_also_by_an_outcome_that_is_switched_off()
    {
        var version = Version(1, CurriculumStatus.Approved);
        Po(version, 1).IsActive = false;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveProgramOutcomeAsync(new SaveProgramOutcomeRequest(version.Id, StampText, null, 1, "Again", null), Token));

        Assert.Equal("FR-ACA-03", error.RuleId);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA03_An_outcome_keeps_its_own_number_when_it_is_changed()
    {
        var version = Version(1, CurriculumStatus.Draft);
        var outcome = Po(version, 1);

        await _service.SaveProgramOutcomeAsync(new SaveProgramOutcomeRequest(version.Id, StampText, outcome.Id, 1, "Problem analysis", "Text"), Token);

        Assert.Equal(("Problem analysis", "Text"), (Assert.Single(_programOutcomes).Title, outcome.Description));
    }

    [Fact]
    public async Task FRACA03_A_course_outcome_is_mapped_to_program_outcomes_with_a_strength()
    {
        var version = Version(1, CurriculumStatus.Draft);
        var course = Course(version, "CSE 1101");
        var (first, second) = (Po(version, 1), Po(version, 2));

        await _service.SaveCourseOutcomeAsync(Request(version, course, null, new(first.Id, 3), new(second.Id, 1)), Token);

        Assert.Equal(course.Id, Assert.Single(_courseOutcomes).CurriculumCourseId);
        Assert.Equal([(first.Id, (byte)3), (second.Id, (byte)1)], _maps.Select(m => (m.ProgramOutcomeId, m.Strength)));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public async Task FRACA03_A_strength_outside_1_to_3_is_refused(int strength)
    {
        var version = Version(1, CurriculumStatus.Draft);
        var course = Course(version, "CSE 1101");

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseOutcomeAsync(Request(version, course, null, new OutcomeMapping(Po(version, 1).Id, strength)), Token));

        Assert.Empty(_courseOutcomes);
    }

    [Fact]
    public async Task FRACA03_A_course_outcome_maps_only_to_active_program_outcomes_of_its_own_version()
    {
        var version = Version(1, CurriculumStatus.Approved);
        var course = Course(version, "CSE 1101");
        var other = Version(2, CurriculumStatus.Approved);
        var foreign = Po(other, 1);
        var off = Po(version, 2);
        off.IsActive = false;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseOutcomeAsync(Request(version, course, null, new OutcomeMapping(foreign.Id, 2)), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseOutcomeAsync(Request(version, course, null, new OutcomeMapping(off.Id, 2)), Token));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.SaveCourseOutcomeAsync(Request(version, Course(other, "CSE 1102"), null), Token));
        Assert.Empty(_courseOutcomes);
    }

    [Theory]
    [InlineData(CurriculumStatus.Draft, 1)]
    [InlineData(CurriculumStatus.Approved, 2)]
    public async Task BR42_A_mapping_taken_away_is_removed_from_a_draft_and_switched_off_after_the_approval(CurriculumStatus status, int rowsLeft)
    {
        var version = Version(1, status);
        var course = Course(version, "CSE 1101");
        var (first, second) = (Po(version, 1), Po(version, 2));
        var outcome = Co(course, 1);
        Map(outcome, first, 3);
        Map(outcome, second, 1);

        await _service.SaveCourseOutcomeAsync(Request(version, course, outcome.Id, new OutcomeMapping(second.Id, 2)), Token);

        Assert.Equal(rowsLeft, _maps.Count);
        var active = Assert.Single(_maps, m => m.IsActive);
        Assert.Equal((second.Id, (byte)2), (active.ProgramOutcomeId, active.Strength));
        Assert.Equal([second.Id], (await _service.GetCourseAsync(version.Id, course.Id, Token)).Outcomes.Single().Strengths.Keys);
    }

    [Fact]
    public async Task BR42_A_mapping_that_was_switched_off_is_used_again()
    {
        var version = Version(1, CurriculumStatus.Approved);
        var course = Course(version, "CSE 1101");
        var programOutcome = Po(version, 1);
        var outcome = Co(course, 1);
        Map(outcome, programOutcome, 3).IsActive = false;

        await _service.SaveCourseOutcomeAsync(Request(version, course, outcome.Id, new OutcomeMapping(programOutcome.Id, 1)), Token);

        Assert.Equal((true, (byte)1), (Assert.Single(_maps).IsActive, _maps[0].Strength));
    }

    [Fact]
    public async Task BR42_Removing_a_program_outcome_of_a_draft_also_removes_its_mappings()
    {
        var version = Version(1, CurriculumStatus.Draft);
        var (first, second) = (Po(version, 1), Po(version, 2));
        var outcome = Co(Course(version, "CSE 1101"), 1);
        Map(outcome, first, 3);
        var kept = Map(outcome, second, 1);

        await _service.RemoveAsync(new OutcomeLineRequest(version.Id, StampText, OutcomeKind.ProgramOutcome, first.Id), Token);

        Assert.Equal([second], _programOutcomes);
        Assert.Equal([kept], _maps);
    }

    [Fact]
    public async Task BR42_Removing_an_objective_or_a_course_outcome_of_a_draft_leaves_nothing_of_it()
    {
        var version = Version(1, CurriculumStatus.Draft);
        _objectives.Add(new ProgramObjective { Id = 1, CurriculumVersionId = version.Id, ObjectiveNo = 1, Description = "Lead" });
        var course = Course(version, "CSE 1101");
        var (gone, kept) = (Co(course, 1), Co(course, 2));
        var programOutcome = Po(version, 1);
        Map(gone, programOutcome, 3);
        var keptMap = Map(kept, programOutcome, 1);

        await _service.RemoveAsync(new OutcomeLineRequest(version.Id, StampText, OutcomeKind.Objective, 1), Token);
        await _service.RemoveAsync(new OutcomeLineRequest(version.Id, StampText, OutcomeKind.CourseOutcome, gone.Id), Token);

        Assert.Empty(_objectives);
        Assert.Equal([kept], _courseOutcomes);
        Assert.Equal([keptMap], _maps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task UI51_Switching_off_an_outcome_of_an_approved_version_needs_a_reason(string? reason)
    {
        var version = Version(1, CurriculumStatus.Approved);
        var outcome = Po(version, 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.RemoveAsync(new OutcomeLineRequest(version.Id, StampText, OutcomeKind.ProgramOutcome, outcome.Id, reason), Token));

        Assert.True(outcome.IsActive);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BR42_Once_approved_every_kind_of_line_is_switched_off_and_on_again()
    {
        var version = Version(1, CurriculumStatus.Approved);
        var objective = new ProgramObjective { Id = 1, CurriculumVersionId = version.Id, ObjectiveNo = 1, Description = "Lead" };
        _objectives.Add(objective);
        var programOutcome = Po(version, 1);
        var courseOutcome = Co(Course(version, "CSE 1101"), 1);
        Map(courseOutcome, programOutcome, 3);
        OutcomeLineRequest[] all =
        [
            new(version.Id, StampText, OutcomeKind.Objective, objective.Id),
            new(version.Id, StampText, OutcomeKind.ProgramOutcome, programOutcome.Id),
            new(version.Id, StampText, OutcomeKind.CourseOutcome, courseOutcome.Id)
        ];

        foreach (var request in all)
            await _service.RemoveAsync(request with { Reason = " Merged with another one. " }, Token);
        Assert.Equal("Merged with another one.", _audit.Summary); // UI-51: the audit log keeps why
        Assert.False(Assert.Single(_objectives).IsActive);
        Assert.False(Assert.Single(_programOutcomes).IsActive);
        Assert.False(Assert.Single(_courseOutcomes).IsActive);

        foreach (var request in all)
            await _service.RestoreAsync(request, Token);
        Assert.True(objective.IsActive && programOutcome.IsActive && courseOutcome.IsActive);
        Assert.True(Assert.Single(_maps).IsActive);
    }

    [Fact]
    public async Task FRACA03_The_version_shows_how_far_each_course_is()
    {
        var version = Version(1, CurriculumStatus.Approved);
        var course = Course(version, "CSE 1101");
        var (active, off) = (Po(version, 1), Po(version, 2));
        off.IsActive = false;
        Map(Co(course, 1), active, 3);
        Map(Co(course, 2), off, 2);
        Co(course, 3).IsActive = false;

        var dto = await _service.GetAsync(version.Id, Token);

        Assert.Equal((2, 1), (Assert.Single(dto.Courses).OutcomeCount, dto.Courses[0].UnmappedCount));
        Assert.Equal((1, 3), (dto.NextObjectiveNo, dto.NextProgramOutcomeNo));
        Assert.Equal((true, false), (dto.Version.CanEdit, dto.Version.RemovesForGood));
    }

    [Fact]
    public async Task FRACA03_A_withdrawn_version_no_longer_changes()
    {
        var version = Version(1, CurriculumStatus.Withdrawn);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveObjectiveAsync(new SaveObjectiveRequest(version.Id, StampText, null, 1, "Lead"), Token));

        Assert.False((await _service.GetAsync(version.Id, Token)).Version.CanEdit);
    }

    [Fact]
    public async Task SR04_Another_department_neither_reads_nor_writes_the_outcomes()
    {
        var version = Version(1, CurriculumStatus.Draft);
        var course = Course(version, "CSE 1101");
        var outcome = Po(version, 1);
        _access.RequireForAsync(Arg.Any<string>(), Cse, Arg.Any<CancellationToken>()).Returns(_ => throw new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(version.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetCourseAsync(version.Id, course.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveCourseOutcomeAsync(Request(version, course, null), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            _service.RemoveAsync(new OutcomeLineRequest(version.Id, StampText, OutcomeKind.ProgramOutcome, outcome.Id), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR04_A_line_of_another_version_is_not_found()
    {
        var version = Version(1, CurriculumStatus.Draft);
        var foreign = Po(Version(2, CurriculumStatus.Draft), 1);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.RemoveAsync(new OutcomeLineRequest(version.Id, StampText, OutcomeKind.ProgramOutcome, foreign.Id), Token));

        Assert.Single(_programOutcomes);
    }

    [Fact]
    public async Task SR12_A_change_made_in_another_window_is_detected()
    {
        var version = Version(1, CurriculumStatus.Draft);

        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _service.SaveObjectiveAsync(new SaveObjectiveRequest(version.Id, "AQI=", null, 1, "Lead"), Token));
    }

    private CurriculumVersion Version(int id, CurriculumStatus status)
    {
        var department = new Department { Id = Cse, Code = "CSE", IdCode = "01", Name = "Computer Science and Engineering" };
        var version = new CurriculumVersion
        {
            Id = id, ProgramId = 1, VersionNo = id, EffectiveFromYear = 2027, Status = status, RowVersion = Stamp,
            Program = new Program { Id = 1, DepartmentId = Cse, Department = department, Code = "BSC-CSE", Name = "B.Sc. (Engg.) in CSE" }
        };
        _versions.Add(version);
        return version;
    }

    private CurriculumCourse Course(CurriculumVersion version, string code)
    {
        var line = new CurriculumCourse
        {
            Id = _lines.Count + 1, CurriculumVersionId = version.Id, CurriculumVersion = version, Course = new Course { Code = code },
            Title = code, YearNo = 1, SemesterNo = 1
        };
        _lines.Add(line);
        return line;
    }

    private ProgramOutcome Po(CurriculumVersion version, byte number)
    {
        var outcome = new ProgramOutcome { Id = _programOutcomes.Count + 1, CurriculumVersionId = version.Id, OutcomeNo = number, Title = $"Outcome {number}" };
        _programOutcomes.Add(outcome);
        return outcome;
    }

    private CourseOutcome Co(CurriculumCourse course, byte number)
    {
        var outcome = new CourseOutcome
        {
            Id = _courseOutcomes.Count + 1, CurriculumCourseId = course.Id, CurriculumCourse = course, OutcomeNo = number, Description = "Explain"
        };
        _courseOutcomes.Add(outcome);
        return outcome;
    }

    private CourseOutcomeMap Map(CourseOutcome outcome, ProgramOutcome programOutcome, byte strength)
    {
        var map = new CourseOutcomeMap
        {
            Id = _maps.Count + 1, CourseOutcomeId = outcome.Id, CourseOutcome = outcome, ProgramOutcomeId = programOutcome.Id,
            ProgramOutcome = programOutcome, Strength = strength
        };
        _maps.Add(map);
        return map;
    }

    private static SaveCourseOutcomeRequest Request(CurriculumVersion version, CurriculumCourse course, int? id, params OutcomeMapping[] mappings) =>
        new(version.Id, StampText, course.Id, id, 1, "Explain", mappings);
}
