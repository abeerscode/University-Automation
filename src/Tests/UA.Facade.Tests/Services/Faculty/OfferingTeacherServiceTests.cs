using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Faculty;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using static UA.Facade.Tests.Fakes.TeachingCampus;

namespace UA.Facade.Tests.Services.Faculty;

/// <summary>FR-FAC-05, FR-FAC-09: who teaches an offering, how two teachers share it, and what a successor takes over.</summary>
public class OfferingTeacherServiceTests
{
    private static readonly Dictionary<string, int> Nothing = [];

    private static readonly Dictionary<string, int> Shared = new()
    {
        ["ContinuousAssessment"] = Sultana, ["SemesterFinal-A"] = Sultana, ["SemesterFinal-B"] = Karim
    };

    private readonly TeachingCampus _teaching = new();
    private readonly OfferingTeacherService _service;

    public OfferingTeacherServiceTests()
    {
        Campus.Allow(Permissions.OfferingTeacherManage);
        _service = new OfferingTeacherService(Campus.Offerings.AsRepository(), _teaching.Assignments.AsRepository(), _teaching.Teachers.AsRepository(), Empty<UserRole>(), Campus.Results.AsRepository(),
            new RoutineHandover(_teaching.Slots.AsRepository(), _teaching.Sessions.AsRepository(), _teaching.Book, Campus.Clock), Campus.Approvals, Campus.Access, Campus.Clock, Campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Campus Campus => _teaching.Campus;

    private Task ShareAsync() => _service.AssignAsync(new AssignTeacherRequest(_teaching.Theory.Id, VersionOf(_teaching.Theory), Karim, Shared, null), Token);

    private Task<int> ReplaceAsync(int newTeacher, string reason = "On study leave from today") =>
        _service.ReplaceAsync(new ReplaceTeacherRequest(_teaching.Current(_teaching.Theory).Id, VersionOf(_teaching.Theory), newTeacher, reason, null), Token);

    [Fact]
    public async Task FRFAC05_A_second_teacher_joins_with_a_part_of_the_course()
    {
        await ShareAsync();

        Assert.Equal([Sultana, Karim], _teaching.Theory.Teachers.Where(t => t.EndedAt is null).Select(t => t.FacultyId));
        Assert.Equal([(MarkComponentType.ContinuousAssessment, null), (MarkComponentType.SemesterFinal, "A")],
            _teaching.Theory.Teachers.Single(t => t.FacultyId == Sultana).Duties.Select(d => (d.ComponentType, d.PaperPart)));
        Assert.Equal([(MarkComponentType.SemesterFinal, "B")], _teaching.Theory.Teachers.Single(t => t.FacultyId == Karim).Duties.Select(d => (d.ComponentType, d.PaperPart)));
    }

    [Fact]
    public async Task FRFAC05_Every_part_and_every_teacher_is_in_the_division()
    {
        var problem = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AssignAsync(
            new AssignTeacherRequest(_teaching.Theory.Id, VersionOf(_teaching.Theory), Karim, new Dictionary<string, int> { ["SemesterFinal-A"] = Karim }, null), Token));

        Assert.Equal("Not every part of the course has a teacher. Choose one for each part.", problem.Message);
    }

    [Fact]
    public async Task FRFAC05_A_part_that_moves_is_ended_and_written_anew()
    {
        await ShareAsync();
        await _service.DivideAsync(_teaching.Theory.Id, VersionOf(_teaching.Theory), new Dictionary<string, int>(Shared) { ["ContinuousAssessment"] = Karim }, Token);

        var sultana = _teaching.Theory.Teachers.Single(t => t.FacultyId == Sultana);
        Assert.Equal(2, sultana.Duties.Count);
        Assert.NotNull(sultana.Duties.Single(d => d.ComponentType == MarkComponentType.ContinuousAssessment).EndedAt);
        Assert.Null(sultana.Duties.Single(d => d.PaperPart == "A").EndedAt);
        Assert.Equal(2, _teaching.Theory.Teachers.Single(t => t.FacultyId == Karim).Duties.Count(d => d.EndedAt is null));
    }

    [Fact]
    public async Task FRFAC05_One_teacher_has_nothing_to_divide() =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DivideAsync(_teaching.Theory.Id, VersionOf(_teaching.Theory), Shared, Token));

    [Fact]
    public async Task FRFAC05_The_same_person_is_not_assigned_twice()
    {
        var problem = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.AssignAsync(new AssignTeacherRequest(_teaching.Theory.Id, VersionOf(_teaching.Theory), Sultana, Shared, null), Token));
        Assert.StartsWith("This person teaches the offering already.", problem.Message);
    }

    [Theory]
    [InlineData(EmployeeStatus.OnLeave)]
    [InlineData(EmployeeStatus.Left)]
    public async Task FRFAC09_Who_is_away_gets_no_new_offering(EmployeeStatus status)
    {
        _teaching.Teacher(Karim).Employee.Status = status;

        var problem = await Assert.ThrowsAsync<BusinessRuleException>(ShareAsync);
        Assert.Equal("FR-FAC-09", problem.RuleId);
    }

    [Fact]
    public async Task FRFAC09_The_account_lasts_until_the_end_of_the_semester()
    {
        _teaching.Teacher(Karim).Employee.UserAccount.ExpiresOn = new(2027, 6, 29);
        await Assert.ThrowsAsync<BusinessRuleException>(ShareAsync);

        _teaching.Teacher(Karim).Employee.UserAccount.ExpiresOn = new(2027, 6, 30);
        await ShareAsync();
    }

    [Fact]
    public async Task SR12_An_old_page_and_a_cancelled_offering_change_nothing()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.AssignAsync(new AssignTeacherRequest(_teaching.Theory.Id, "b2xk", Karim, Shared, null), Token));

        _teaching.Theory.Status = OfferingStatus.Cancelled;
        await Assert.ThrowsAsync<BusinessRuleException>(ShareAsync);
        Assert.Single(_teaching.Theory.Teachers);
    }

    [Fact]
    public async Task SR04_Another_department_assigns_nobody()
    {
        Campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(ShareAsync);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetChoicesAsync(_teaching.Theory.Id, Token));
    }

    [Fact]
    public async Task BR41_A_paper_order_is_kept_with_the_assignment()
    {
        Campus.Approvals.RequireAsync("CSE-ORD-2027-0001", ApprovalTypeCodes.OtherOrder, Cse, Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(77);

        await _service.AssignAsync(new AssignTeacherRequest(_teaching.Theory.Id, VersionOf(_teaching.Theory), Karim, Shared, "CSE-ORD-2027-0001"), Token);
        Assert.Equal(77, _teaching.Assignments[^1].ApprovalRecordId);
    }

    [Fact]
    public async Task FRFAC09_The_successor_takes_the_parts_and_the_weekly_classes_over()
    {
        await ShareAsync();
        var old = _teaching.Theory.Teachers.Single(t => t.FacultyId == Sultana);
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2)), _teaching.Theory, Sultana, DayOfWeek.Monday);
        Campus.Clock.Now = At(2027, 2, 1); // a Monday
        var cancelledAhead = _teaching.AddSession(slot, new(2027, 2, 8), ClassStatus.Cancelled);
        var makeUp = _teaching.AddSession(slot, new(2027, 2, 10), ClassStatus.Planned);
        makeUp.RoutineSlotId = null;

        await _service.ReplaceAsync(new ReplaceTeacherRequest(old.Id, VersionOf(_teaching.Theory), Dipa, " On study leave ", null), Token);

        Assert.Equal("On study leave", old.EndReason);
        Assert.All(old.Duties, d => Assert.NotNull(d.EndedAt));
        var successor = _teaching.Theory.Teachers.Single(t => t.FacultyId == Dipa);
        Assert.Equal(old.Id, successor.ReplacesId);
        Assert.Equal(2, successor.Duties.Count);
        Assert.Equal(new DateOnly(2027, 1, 31), slot.EffectiveTo);
        var next = _teaching.Slots.Single(s => s.FacultyId == Dipa);
        Assert.Equal((new DateOnly(2027, 2, 1), DayOfWeek.Monday, 1), (next.EffectiveFrom, next.DayOfWeek, next.RoomId));
        Assert.Equal((Dipa, next), (cancelledAhead.FacultyId, cancelledAhead.RoutineSlot));
        Assert.Equal(Dipa, makeUp.FacultyId);
    }

    [Fact]
    public async Task FRFAC09_A_class_held_today_stays_with_the_person_who_held_it()
    {
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, At(2027, 1, 2)), _teaching.Theory, Sultana, DayOfWeek.Monday);
        Campus.Clock.Now = At(2027, 2, 1);
        var held = _teaching.AddSession(slot, new(2027, 2, 1), ClassStatus.Held);

        await ReplaceAsync(Karim);

        Assert.Equal(Sultana, held.FacultyId);
        Assert.Equal(new DateOnly(2027, 2, 1), slot.EffectiveTo);
        Assert.Equal(new DateOnly(2027, 2, 2), _teaching.Slots.Single(s => s.FacultyId == Karim).EffectiveFrom);
    }

    [Fact]
    public async Task FRFAC09_Before_the_teaching_starts_the_class_simply_belongs_to_the_successor()
    {
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday);

        await ReplaceAsync(Karim);

        Assert.NotNull(slot.CancelledAt);
        Assert.Equal(new DateOnly(2027, 1, 11), _teaching.Slots.Single(s => s.FacultyId == Karim).EffectiveFrom);
    }

    [Fact]
    public async Task FRFAC09_A_replacement_has_a_reason()
    {
        var problem = await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync(Karim, " "));
        Assert.StartsWith("The reason is missing.", problem.Message);
    }

    [Fact]
    public async Task FRFAC05_The_last_teacher_is_taken_off_and_the_gap_is_filled_later()
    {
        var slot = _teaching.AddSlot(_teaching.AddRoutine(Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday);
        await _service.EndAsync(new EndTeacherRequest(_teaching.Current(_teaching.Theory).Id, VersionOf(_teaching.Theory), "Too many offerings", Nothing), Token);
        Assert.DoesNotContain(_teaching.Theory.Teachers, t => t.EndedAt is null);
        Assert.Null(slot.CancelledAt);

        await _service.AssignAsync(new AssignTeacherRequest(_teaching.Theory.Id, VersionOf(_teaching.Theory), Karim, Nothing, null), Token);
        Assert.Equal(Karim, _teaching.Current(_teaching.Theory).FacultyId);
        Assert.Empty(_teaching.Current(_teaching.Theory).Duties);
        Assert.Contains(_teaching.Slots, s => s.FacultyId == Karim && s.CancelledAt is null);
    }

    [Fact]
    public async Task FRFAC05_When_one_of_two_leaves_the_other_does_everything()
    {
        await ShareAsync();
        var karim = _teaching.Theory.Teachers.Single(t => t.FacultyId == Karim);
        await _service.EndAsync(new EndTeacherRequest(karim.Id, VersionOf(_teaching.Theory), "Moved to another course", Nothing), Token);

        Assert.All(_teaching.Theory.Teachers.SelectMany(t => t.Duties), d => Assert.NotNull(d.EndedAt));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.EndAsync(new EndTeacherRequest(karim.Id, VersionOf(_teaching.Theory), "Again", Nothing), Token));
    }

    [Fact]
    public async Task FRFAC05_After_the_semester_only_the_Chairman_replaces_until_the_marks_are_published()
    {
        Campus.Clock.Now = At(2027, 7, 1);
        await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync(Karim)); // the Coordinator

        Campus.Access.FindScopeAsync(Permissions.OfferingTeacherManage, Roles.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], [Roles.DepartmentChairman]));
        await Assert.ThrowsAsync<BusinessRuleException>(ShareAsync); // fills no gap
        await ReplaceAsync(Karim);
        Assert.Equal(Karim, _teaching.Current(_teaching.Theory).FacultyId);

        var result = Campus.AddResult(Nusrat, Campus.Algorithms, "A", 3.75m);
        result.ExamEntryCourse = new ExamEntryCourse { OfferingId = _teaching.Theory.Id };
        var problem = await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync(Sultana));
        Assert.StartsWith("The result of this course is published", problem.Message);
    }

    [Fact]
    public async Task FRFAC05_After_the_semester_the_right_of_the_Chairman_is_checked_on_the_server()
    {
        Campus.Clock.Now = At(2027, 7, 1);
        Campus.Access.FindScopeAsync(Permissions.OfferingTeacherManage, Roles.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Cse], []));
        Campus.Access.RequireRoleForAsync(Permissions.OfferingTeacherManage, Roles.DepartmentChairman, Cse, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => ReplaceAsync(Karim));
    }

    [Fact]
    public async Task FRFAC05_The_choices_leave_out_the_present_teacher_and_who_is_away()
    {
        Assert.Equal(["Mr. Karim", "Ms. Dipa"], (await _service.GetChoicesAsync(_teaching.Theory.Id, Token)).Select(t => t.Name));

        _teaching.Teacher(Karim).Employee.Status = EmployeeStatus.OnLeave;
        Assert.Equal(["Ms. Dipa"], (await _service.GetChoicesAsync(_teaching.Theory.Id, Token)).Select(t => t.Name));
    }
}
