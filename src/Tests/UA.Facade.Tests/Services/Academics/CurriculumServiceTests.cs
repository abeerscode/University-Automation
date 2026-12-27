using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class CurriculumServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private const int Writer = 7;
    private const int RegistrarUser = 9;
    private static readonly byte[] Stamp = [1];
    private static readonly string StampText = Convert.ToBase64String(Stamp);

    private readonly Department _cse = new() { Id = Cse, Code = "CSE", IdCode = "01", Name = "Computer Science and Engineering" };
    private readonly Department _bba = new() { Id = Bba, Code = "BBA", IdCode = "02", Name = "Business Administration" };
    private readonly List<Program> _programs = [];
    private readonly List<CurriculumVersion> _versions = [];
    private readonly List<CurriculumCourse> _lines = [];
    private readonly List<CoursePrerequisite> _links = [];
    private readonly List<Course> _courses = [];
    private readonly List<MarkScheme> _schemes = [];
    private readonly List<Batch> _batches = [];
    private readonly List<AuditEntry> _audit = [];
    private readonly List<ProgramObjective> _objectives = [];
    private readonly List<ProgramOutcome> _programOutcomes = [];
    private readonly List<CourseOutcome> _courseOutcomes = [];
    private readonly List<CourseOutcomeMap> _maps = [];
    private readonly IConfigurationParameterService _parameters = Substitute.For<IConfigurationParameterService>();
    private readonly IApprovalReferenceService _references = Substitute.For<IApprovalReferenceService>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly FakeUser _user = new(RegistrarUser, new HeldRole(Roles.Registrar));
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly HashSet<string> _universityWide = [Permissions.CurriculumView, Permissions.CurriculumEdit, Permissions.CurriculumApprove];
    private readonly CurriculumService _service;

    public CurriculumServiceTests()
    {
        _programs.AddRange(
        [
            new Program { Id = 1, DepartmentId = Cse, Department = _cse, Code = "BSC-CSE", Name = "B.Sc. (Engg.) in CSE" },
            new Program { Id = 2, DepartmentId = Bba, Department = _bba, Code = "BBA", Name = "BBA" }
        ]);
        _schemes.AddRange(
        [
            Scheme(1, Cse, CourseType.Theory, "Theory"), Scheme(2, Cse, CourseType.Sessional, "Sessional"),
            Scheme(3, Cse, CourseType.ProjectThesis, "Project or thesis"), Scheme(4, Cse, CourseType.VivaVoce, "Old viva", isActive: false),
            Scheme(5, Bba, CourseType.Theory, "Theory")
        ]);
        _parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMin, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(15m);
        _parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMax, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(25m);
        _parameters.GetDecimalAsync(ParameterCodes.ProgramCreditsMin, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(140m);
        _access.MayAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => _universityWide.Contains(call.ArgAt<string>(0)));
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => _universityWide.Contains(call.ArgAt<string>(0))
                ? new AccessScopeDto(true, [], [Roles.Registrar])
                : throw new AccessDeniedException("No."));
        _references.RequireAsync("AC-CUR-2026-0001", ApprovalTypeCodes.Curriculum, Cse, ApprovingBodyCodes.AcademicCouncil, Arg.Any<CancellationToken>())
            .Returns(55);
        _access.FindScopeAsync(Permissions.CurriculumEdit, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentChairman]));
        _service = new CurriculumService(
            _versions.AsRepository(), _lines.AsDraftLineRepository(), _links.AsDraftLineRepository(), _courses.AsRepository(),
            _programs.AsRepository(), _schemes.AsRepository(), _batches.AsRepository(), _audit.AsRepository(),
            new OutcomeLines(_objectives.AsDraftLineRepository(), _programOutcomes.AsDraftLineRepository(), _courseOutcomes.AsDraftLineRepository(),
                _maps.AsDraftLineRepository(), _audit.AsRepository()), _parameters, _references, _access, _user, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRACA02_SR04_Department_reader_lists_only_own_versions()
    {
        Version(1, 1, CurriculumStatus.Approved);
        Version(2, 2, CurriculumStatus.Draft);
        _access.RequireAsync(Permissions.CurriculumView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], [Roles.DepartmentChairman]));

        var page = await _service.SearchAsync(new CurriculumSearchRequest(null, null, 1), Token);

        Assert.Equal("BBA", Assert.Single(page.Items).ProgramCode);
    }

    [Fact]
    public async Task UI39_The_list_offers_Edit_only_for_a_draft_of_a_department_the_user_may_change()
    {
        Version(1, 1, CurriculumStatus.Approved);
        Version(2, 1, CurriculumStatus.Draft);
        Version(3, 2, CurriculumStatus.Draft);

        var page = await _service.SearchAsync(new CurriculumSearchRequest(null, null, 1), Token);

        Assert.Equal([1, 2, 3], page.Items.Select(v => v.Id).Order());
        Assert.Equal([2], page.Items.Where(v => v.MayEdit).Select(v => v.Id));
    }

    [Fact]
    public async Task FRACA02_Version_shows_courses_by_semester_with_credits_prerequisites_and_BR06_problems()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        var basics = Line(version, "CSE 1101", 1, 1, 3m, 1);
        var data = Line(version, "CSE 1201", 1, 2, 3m, 1);
        Link(data, basics);

        var dto = await _service.GetAsync(version.Id, Token);

        Assert.Equal(8, dto.Semesters.Count);
        Assert.Equal(3m, dto.Semesters[0].Credits);
        Assert.Equal("CSE 1101", Assert.Single(Assert.Single(dto.Semesters[1].Courses).Prerequisites).CourseCode);
        Assert.Equal([basics.Id], dto.Semesters[1].Courses[0].PossiblePrerequisiteIds);
        Assert.Empty(dto.Semesters[0].Courses[0].PossiblePrerequisiteIds);
        Assert.Equal(6m, dto.TotalCredits);
        Assert.Equal(9, dto.CreditProblems.Count);
        Assert.True(dto.CanEdit && dto.CanApprove && dto.CanWithdraw);
    }

    [Fact]
    public async Task FRACA02_SR04_A_version_of_another_department_is_refused()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        _access.RequireAsync(Permissions.CurriculumView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], [Roles.DepartmentChairman]));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(version.Id, Token));
    }

    [Fact]
    public async Task FRACA02_A_new_draft_gets_the_next_number_and_copies_courses_and_prerequisites()
    {
        var old = Version(1, 1, CurriculumStatus.Approved);
        var basics = Line(old, "CSE 1101", 1, 1, 3m, 1);
        Link(Line(old, "CSE 1201", 1, 2, 3m, 1), basics);

        var id = await _service.CreateAsync(new CreateCurriculumRequest(1, 2027, old.Id), Token);

        var draft = _versions.Single(v => v.Id == id);
        Assert.Equal((2, (short)2027, CurriculumStatus.Draft), (draft.VersionNo, draft.EffectiveFromYear, draft.Status));
        Assert.Equal(2, draft.Courses.Count);
        Assert.Equal("CSE 1101", draft.Courses.Single(c => c.YearNo == 1 && c.SemesterNo == 2).Prerequisites.Single().RequiredCurriculumCourse.Title);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA02_SR04_A_draft_outside_the_department_scope_is_refused()
    {
        _access.RequireForAsync(Permissions.CurriculumEdit, Bba, Arg.Any<CancellationToken>()).Returns(_ => throw new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CreateAsync(new CreateCurriculumRequest(2, 2027, null), Token));
        Assert.Empty(_versions);
    }

    [Fact]
    public async Task FRACA02_A_course_is_added_with_the_type_of_its_mark_scheme_and_a_new_course_code()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);

        await _service.SaveCourseAsync(Course(version, null, "  CSE   1102 ", "Programming Lab", 1.5m, 1, 1, 1, markSchemeId: 2), Token);

        var line = Assert.Single(_lines);
        Assert.Equal(("CSE 1102", CourseType.Sessional, 1.5m), (line.Course.Code, line.CourseType, line.Credits));
        Assert.Equal(Cse, Assert.Single(_courses).DepartmentId);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA02_The_same_course_twice_in_a_version_is_refused()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        Line(version, "CSE 1101", 1, 1, 3m, 1);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseAsync(Course(version, null, "CSE 1101", "Again", 3m, 2, 1, 1, 1), Token));

        Assert.Equal("FR-ACA-02", error.RuleId);
    }

    [Theory]
    [InlineData(5, "BR-07")]
    [InlineData(4, "BR-07")]
    public async Task BR07_A_mark_scheme_of_another_department_or_switched_off_is_refused(int markSchemeId, string ruleId)
    {
        var version = Version(1, 1, CurriculumStatus.Draft);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseAsync(Course(version, null, "CSE 4100", "Viva", 1m, 4, 2, 1, markSchemeId), Token));

        Assert.Equal(ruleId, error.RuleId);
        Assert.Empty(_lines);
    }

    [Fact]
    public async Task BR07_Only_a_project_runs_over_two_semesters()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);

        await _service.SaveCourseAsync(Course(version, null, "CSE 4000", "Project", 6m, 4, 1, 2, markSchemeId: 3), Token);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseAsync(Course(version, null, "CSE 4001", "Theory", 3m, 4, 1, 2, markSchemeId: 1), Token));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.25)]
    public async Task BR06_Credits_must_be_positive_with_one_decimal_place(decimal credits)
    {
        var version = Version(1, 1, CurriculumStatus.Draft);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseAsync(Course(version, null, "CSE 1101", "Course", credits, 1, 1, 1, 1), Token));

        Assert.Equal("BR-06", error.RuleId);
    }

    [Fact]
    public async Task BR05_An_approved_version_never_changes()
    {
        var version = Version(1, 1, CurriculumStatus.Approved);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseAsync(Course(version, null, "CSE 1101", "Course", 3m, 1, 1, 1, 1), Token));

        Assert.Equal("BR-05", error.RuleId);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA02_SR12_A_change_made_in_another_window_is_detected()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);

        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _service.SaveCourseAsync(Course(version, null, "CSE 1101", "Course", 3m, 1, 1, 1, 1) with { RowVersion = "AQI=" }, Token));
    }

    [Fact]
    public async Task BR08_Moving_a_course_before_its_prerequisite_is_refused()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        var basics = Line(version, "CSE 1101", 1, 1, 3m, 1);
        var data = Line(version, "CSE 1201", 1, 2, 3m, 1);
        Link(data, basics);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveCourseAsync(Course(version, data.Id, "CSE 1201", "Data structures", 3m, 1, 1, 1, 1), Token));

        Assert.Equal("BR-08", error.RuleId);
    }

    [Fact]
    public async Task BR08_A_prerequisite_must_be_of_an_earlier_semester()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        var basics = Line(version, "CSE 1101", 1, 1, 3m, 1);
        var same = Line(version, "CSE 1103", 1, 1, 3m, 1);
        var later = Line(version, "CSE 1201", 1, 2, 3m, 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SetPrerequisitesAsync(new SetPrerequisitesRequest(version.Id, StampText, same.Id, [basics.Id]), Token));
        await _service.SetPrerequisitesAsync(new SetPrerequisitesRequest(version.Id, StampText, later.Id, [basics.Id, same.Id]), Token);

        Assert.Equal([basics.Id, same.Id], _links.Where(l => l.CurriculumCourseId == later.Id).Select(l => l.RequiredCurriculumCourseId));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA02_Removing_a_course_of_a_draft_also_removes_the_prerequisites_that_name_it()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        var basics = Line(version, "CSE 1101", 1, 1, 3m, 1);
        var data = Line(version, "CSE 1201", 1, 2, 3m, 1);
        Link(data, basics);

        await _service.RemoveCourseAsync(new RemoveCurriculumCourseRequest(version.Id, StampText, basics.Id), Token);

        Assert.Equal([data], _lines);
        Assert.Empty(_links);
    }

    [Fact]
    public async Task FRACA03_A_copied_draft_starts_with_the_active_objectives_outcomes_and_mappings()
    {
        var old = Version(1, 1, CurriculumStatus.Approved);
        Outcomes(old, Line(old, "CSE 1101", 1, 1, 3m, 1));
        _programOutcomes.Add(new ProgramOutcome { Id = 2, CurriculumVersionId = old.Id, OutcomeNo = 2, Title = "Off", IsActive = false });
        _maps.Add(new CourseOutcomeMap { Id = 2, CourseOutcomeId = 1, ProgramOutcomeId = 2, Strength = 1 });

        var id = await _service.CreateAsync(new CreateCurriculumRequest(1, 2027, old.Id), Token);

        var draft = _versions.Single(v => v.Id == id);
        Assert.Equal("Lead", _objectives.Single(o => o.CurriculumVersion == draft).Description);
        var programOutcome = _programOutcomes.Single(o => o.CurriculumVersion == draft);
        var courseOutcome = _courseOutcomes.Single(o => o.CurriculumCourse == draft.Courses.Single());
        var map = _maps.Single(m => m.CourseOutcome == courseOutcome);
        Assert.Equal((programOutcome, (byte)3), (map.ProgramOutcome, map.Strength));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA03_Removing_a_course_of_a_draft_also_removes_its_outcomes()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);
        var line = Line(version, "CSE 1101", 1, 1, 3m, 1);
        Outcomes(version, line);

        await _service.RemoveCourseAsync(new RemoveCurriculumCourseRequest(version.Id, StampText, line.Id), Token);

        Assert.Empty(_courseOutcomes);
        Assert.Empty(_maps);
        Assert.Single(_programOutcomes);
    }

    [Theory]
    [InlineData("objective")]
    [InlineData("program outcome")]
    [InlineData("course outcome")]
    [InlineData("mapping")]
    public async Task BR43_The_writer_of_an_objective_an_outcome_or_a_mapping_cannot_approve_the_version(string what)
    {
        var draft = FullDraft(year: 2027);
        Outcomes(draft, _lines[0]);
        AuditableEntity written = what switch
        {
            "objective" => _objectives[0],
            "program outcome" => _programOutcomes[0],
            "course outcome" => _courseOutcomes[0],
            _ => _maps[0]
        };
        written.UpdatedBy = RegistrarUser;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Equal("BR-43", error.RuleId);
    }

    [Theory]
    [InlineData("aca.ProgramOutcome", "CurriculumVersionId")]
    [InlineData("aca.CourseOutcome", "CurriculumCourseId")]
    [InlineData("aca.CourseOutcomeMap", "CourseOutcomeId")]
    public async Task BR43_An_earlier_writer_of_an_outcome_found_in_the_audit_log_cannot_approve(string table, string field)
    {
        var draft = FullDraft(year: 2027);
        Outcomes(draft, _lines[0]);
        var entry = new AuditEntry { Id = 1, EntityName = table, EntityKey = "999", UserAccountId = RegistrarUser };
        // The version, its first course and its course outcome all have the ID 1.
        entry.Changes.Add(new AuditEntryChange { FieldName = field, NewValue = "1" });
        _audit.Add(entry);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Equal("BR-43", error.RuleId);
    }

    [Fact]
    public async Task BR41_Approval_stores_the_Academic_Council_reference_and_the_version_it_replaces()
    {
        var old = Version(1, 1, CurriculumStatus.Approved, year: 2020);
        var draft = FullDraft(year: 2027);

        await _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token);

        Assert.Equal((CurriculumStatus.Approved, (int?)55, (int?)old.Id), (draft.Status, draft.ApprovalRecordId, draft.SupersedesId));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRSEC14_An_imported_version_is_approved_between_the_ones_that_exist()
    {
        var oldest = Version(1, 1, CurriculumStatus.Approved, year: 2018);
        var newest = Version(2, 1, CurriculumStatus.Approved, year: 2027);
        newest.SupersedesId = oldest.Id;
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2027, CurriculumVersionId = newest.Id });
        var draft = FullDraft(year: 2022);
        var request = new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001");
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(request, Token)); // written on screen

        draft.ImportBatchId = 5;
        await _service.ApproveAsync(request, Token);

        Assert.Equal((CurriculumStatus.Approved, (int?)oldest.Id), (draft.Status, draft.SupersedesId));
        Assert.Equal(draft.Id, newest.SupersedesId);
    }

    [Fact]
    public async Task BR43_Nobody_approves_a_curriculum_they_wrote()
    {
        var draft = FullDraft(year: 2027);
        _lines[3].UpdatedBy = RegistrarUser;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Equal("BR-43", error.RuleId);
        Assert.Equal(CurriculumStatus.Draft, draft.Status);
    }

    [Fact]
    public async Task BR43_The_writer_of_the_version_or_of_a_prerequisite_cannot_approve_it()
    {
        var draft = FullDraft(year: 2027);
        draft.CreatedBy = RegistrarUser;
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        draft.CreatedBy = Writer;
        Link(_lines[2], _lines[0]);
        _links[0].CreatedBy = RegistrarUser;
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));
        Assert.Equal(CurriculumStatus.Draft, draft.Status);
    }

    [Fact]
    public async Task BR43_An_earlier_writer_found_in_the_audit_log_cannot_approve_it()
    {
        var draft = FullDraft(year: 2027);
        var entry = new AuditEntry { Id = 1, EntityName = "aca.CurriculumCourse", EntityKey = "999", UserAccountId = RegistrarUser };
        entry.Changes.Add(new AuditEntryChange { FieldName = "CurriculumVersionId", NewValue = draft.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        _audit.Add(entry);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Equal("BR-43", error.RuleId);
    }

    [Fact]
    public async Task BR05_A_withdrawn_version_does_not_block_the_approval_of_a_new_one()
    {
        var withdrawn = Version(1, 1, CurriculumStatus.Withdrawn, year: 2027);
        var draft = FullDraft(year: 2027);

        await _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token);

        Assert.Equal((CurriculumStatus.Approved, (int?)null), (draft.Status, draft.SupersedesId));
        Assert.NotEqual(withdrawn.Id, draft.Id);
    }

    [Fact]
    public async Task BR06_Approval_is_refused_while_the_credits_are_outside_the_limits()
    {
        var draft = FullDraft(year: 2027);
        _lines.RemoveAt(0);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Equal("BR-06", error.RuleId);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BR05_A_new_version_applies_only_to_batches_after_the_approved_ones()
    {
        Version(1, 1, CurriculumStatus.Approved, year: 2027);
        var draft = FullDraft(year: 2027);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Equal("BR-05", error.RuleId);
    }

    [Fact]
    public async Task BR05_A_batch_already_made_keeps_its_version()
    {
        var draft = FullDraft(year: 2027);
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2027, CurriculumVersionId = 99 });

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));

        Assert.Contains("2028", error.Message);
    }

    [Fact]
    public async Task FRACA02_SR04_Approval_outside_the_scope_is_refused()
    {
        var draft = FullDraft(year: 2027);
        _access.RequireForAsync(Permissions.CurriculumApprove, Cse, Arg.Any<CancellationToken>()).Returns(_ => throw new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            _service.ApproveAsync(new ApproveCurriculumRequest(draft.Id, StampText, "AC-CUR-2026-0001"), Token));
    }

    [Fact]
    public async Task FRACA06_A_version_names_the_batches_that_follow_it()
    {
        var version = Version(1, 1, CurriculumStatus.Approved);
        _batches.AddRange([new Batch { Id = 1, CurriculumVersionId = 1, AdmissionYear = 2027 }, new Batch { Id = 2, CurriculumVersionId = 1, AdmissionYear = 2026 }]);

        var dto = await _service.GetAsync(version.Id, Token);
        Assert.Equal([2026, 2027], dto.BatchYears);
        Assert.False(dto.CanWithdraw);
    }

    [Fact]
    public async Task BR05_An_approved_version_that_a_batch_follows_cannot_be_withdrawn()
    {
        var version = Version(1, 1, CurriculumStatus.Approved);
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2026, CurriculumVersionId = version.Id });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.WithdrawAsync(new WithdrawCurriculumRequest(version.Id, StampText, "Replaced"), Token));
        Assert.Equal(CurriculumStatus.Approved, version.Status);
    }

    [Fact]
    public async Task FRACA02_A_draft_is_withdrawn_with_its_reason_and_stays_readable()
    {
        var version = Version(1, 1, CurriculumStatus.Draft);

        await _service.WithdrawAsync(new WithdrawCurriculumRequest(version.Id, StampText, "  Written for the wrong year "), Token);

        Assert.Equal((CurriculumStatus.Withdrawn, "Written for the wrong year"), (version.Status, version.WithdrawalReason));
    }

    private static MarkScheme Scheme(int id, int departmentId, CourseType type, string name, bool isActive = true) =>
        new() { Id = id, DepartmentId = departmentId, CourseType = type, Name = name, IsActive = isActive };

    private CurriculumVersion Version(int id, int programId, CurriculumStatus status, short year = 2026)
    {
        var version = new CurriculumVersion
        {
            Id = id, ProgramId = programId, Program = _programs.Single(p => p.Id == programId), VersionNo = id, EffectiveFromYear = year,
            Status = status, RowVersion = Stamp, CreatedBy = Writer
        };
        _versions.Add(version);
        return version;
    }

    /// <summary>Eight semesters of 18 credits each: 144 in all, within every default limit.</summary>
    private CurriculumVersion FullDraft(short year)
    {
        var draft = Version(_versions.Count + 1, 1, CurriculumStatus.Draft, year);
        for (var i = 0; i < 8; i++)
        {
            Line(draft, $"CSE {i / 2 + 1}{i % 2 + 1}01", i / 2 + 1, i % 2 + 1, 15m, 1);
            Line(draft, $"CSE {i / 2 + 1}{i % 2 + 1}02", i / 2 + 1, i % 2 + 1, 3m, 2);
        }
        return draft;
    }

    private CurriculumCourse Line(CurriculumVersion version, string code, int year, int semester, decimal credits, int markSchemeId)
    {
        var course = new Course { Id = _courses.Count + 1, DepartmentId = version.Program.DepartmentId, Code = code };
        _courses.Add(course);
        var scheme = _schemes.Single(s => s.Id == markSchemeId);
        var line = new CurriculumCourse
        {
            Id = _lines.Select(l => l.Id).DefaultIfEmpty().Max() + 1, CurriculumVersionId = version.Id, CurriculumVersion = version,
            CourseId = course.Id, Course = course, Title = code, YearNo = (byte)year, SemesterNo = (byte)semester, Credits = credits,
            CourseType = scheme.CourseType, MarkSchemeId = scheme.Id, MarkScheme = scheme, CreatedBy = Writer
        };
        _lines.Add(line);
        version.Courses.Add(line);
        return line;
    }

    /// <summary>One objective, one program outcome and one course outcome mapped to it with strength 3.</summary>
    private void Outcomes(CurriculumVersion version, CurriculumCourse line)
    {
        _objectives.Add(new ProgramObjective { Id = 1, CurriculumVersionId = version.Id, ObjectiveNo = 1, Description = "Lead", CreatedBy = Writer });
        _programOutcomes.Add(new ProgramOutcome { Id = 1, CurriculumVersionId = version.Id, OutcomeNo = 1, Title = "Knowledge", CreatedBy = Writer });
        _courseOutcomes.Add(new CourseOutcome { Id = 1, CurriculumCourseId = line.Id, OutcomeNo = 1, Description = "Explain", CreatedBy = Writer });
        _maps.Add(new CourseOutcomeMap { Id = 1, CourseOutcomeId = 1, ProgramOutcomeId = 1, Strength = 3, CreatedBy = Writer });
    }

    private void Link(CurriculumCourse course, CurriculumCourse required) =>
        _links.Add(new CoursePrerequisite
        {
            Id = _links.Count + 1, CurriculumCourseId = course.Id, CurriculumCourse = course, RequiredCurriculumCourseId = required.Id,
            RequiredCurriculumCourse = required, CreatedBy = Writer
        });

    private static SaveCurriculumCourseRequest Course(
        CurriculumVersion version, int? lineId, string code, string title, decimal credits, int year, int semester, int duration, int markSchemeId) =>
        new(version.Id, StampText, lineId, code, title, credits, year, semester, duration, markSchemeId);
}
