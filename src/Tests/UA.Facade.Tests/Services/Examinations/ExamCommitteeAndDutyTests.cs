using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>FR-EXM-01 to FR-EXM-03, BR-30 to BR-32, BR-42, BR-43: the examination, its committees and their duties.</summary>
public class ExamCommitteeAndDutyTests
{
    private const string Reference = "CSE-EXC-2027-0001";
    private const int Head = 11;
    private const int Outsider = 21;

    private readonly Campus _campus = new();
    private readonly FakeUser _user = new(Head);
    private readonly List<ExamCommittee> _committees = [];
    private readonly List<ExamCommitteeMember> _members = [];
    private readonly List<ExamDuty> _duties = [];
    private readonly List<ExamSitting> _sittings = [];
    private readonly List<OfferingTeacher> _teaching = [];
    private readonly List<FacultyMember> _teachers = [];
    private readonly List<ExternalExaminer> _externals = [];
    private readonly ApprovalRecord _approval = new() { Id = 31, ReferenceNo = Reference, Subject = "Examination committee of the batch 2026" };
    private readonly ExamEventService _events;
    private readonly ExamCommitteeService _service;
    private readonly ExamDutyService _dutyService;

    public ExamCommitteeAndDutyTests()
    {
        Enter(Permissions.ExamScheduleView, Permissions.ExamEventManage, Permissions.ExamCommitteeView, Permissions.ExamCommitteeManage, Permissions.ExamDutyAssign);
        AddTeacher(1, Head, "Prof. Rahman", Designation.AssociateProfessor);
        AddTeacher(2, 12, "Dr. Sultana", Designation.AssistantProfessor);
        AddTeacher(3, 13, "Dr. Karim", Designation.AssistantProfessor);
        AddTeacher(4, 14, "Dr. Akter", Designation.AssistantProfessor);
        AddTeacher(5, 15, "Mr. Hasan", Designation.Lecturer);
        AddTeacher(6, 16, "Prof. Alam", Designation.Professor);
        AddTeacher(7, 17, "Prof. Chowdhury", Designation.Professor, Bba);
        _externals.Add(new ExternalExaminer { Id = 1, UserAccountId = Outsider, UserAccount = Account(Outsider), NameEnglish = "Prof. Islam", Designation = Designation.Professor, University = "Another University" });
        _campus.Approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "No."));
        _campus.Approvals.RequireAsync(Reference, ApprovalTypeCodes.ExaminationCommittee, Cse, ApprovingBodyCodes.AcademicCommittee, Arg.Any<CancellationToken>()).Returns(31);
        _campus.Parameters.GetIntAsync(ParameterCodes.TabulatorsPerCommittee, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(2);
        _campus.Saving = Sync;

        var head = new UserRole { Id = 1, UserAccountId = Head, DepartmentId = Cse, StartDate = new(2026, 1, 1), Role = new Role { Code = Roles.DepartmentChairman } };
        var people = new ExamPeople(_teachers.AsRepository(), _externals.AsRepository(), new List<UserRole> { head }.AsRepository(), _user, _campus.Clock);
        var routine = new ExamRoutineBook(_campus.ExamCourses.AsRepository(), Empty<ExamSlot>(), _sittings.AsRepository(), _campus.Offerings.AsRepository(), Empty<RegistrationCourse>(), Empty<Room>(),
            _campus.CalendarEvents.AsRepository(), Empty<WeeklyHoliday>(), _campus.Students.AsRepository(), _campus.Notifications, _campus.Clock);
        var examined = new ExamCourseBook(_campus.Exams.AsRepository(), _committees.AsRepository(), _campus.ExamCourses.AsRepository(), _campus.Offerings.AsRepository(), routine, _campus.Clock);
        var book = new ExamCommitteeBook(_committees.AsRepository(), _members.AsRepository(), _campus.ExamCourses.AsRepository(), _duties.AsRepository(), _campus.Offerings.AsRepository(), examined, people,
            _campus.Parameters, _campus.Access);
        var semesters = new AttendanceBook(_campus.Terms.AsRepository(), _campus.CalendarEvents.AsRepository(), _campus.Registrations.AsRepository(), Empty<RegistrationCourse>(), Empty<AttendanceRecord>(),
            Empty<ExcusedAbsence>(), Empty<AttendanceStanding>(), Empty<AttendanceScale>(), Empty<MentorAssignment>(), Empty<Notification>(), _campus.Parameters, _campus.Notifications, _campus.Clock);
        var batches = new List<Batch> { _campus.Batch }.AsRepository();
        _events = new ExamEventService(_campus.Exams.AsRepository(), _campus.Terms.AsRepository(), _campus.CalendarEvents.AsRepository(), batches, _committees.AsRepository(), _campus.ExamCourses.AsRepository(),
            _campus.Forms.AsRepository(), examined, routine, _campus.Access, _campus.Clock, _campus.UnitOfWork);
        _service = new ExamCommitteeService(_committees.AsRepository(), _members.AsRepository(), _duties.AsRepository(), batches, _campus.Terms.AsRepository(), new List<ApprovalRecord> { _approval }.AsRepository(),
            book, examined, people, semesters, _campus.Approvals, _campus.Access, _campus.Clock, _campus.UnitOfWork);
        var accounts = _teachers.Select(t => t.Employee.UserAccount).Concat(_externals.Select(e => e.UserAccount)).ToList();
        _dutyService = new ExamDutyService(_duties.AsRepository(), _members.AsRepository(), _teaching.AsRepository(), _campus.ExamCourses.AsRepository(), _campus.CalendarEvents.AsRepository(), accounts.AsRepository(),
            book, examined, routine, _campus.Entry, people, _campus.Notifications, _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ExamCommittee Committee => Assert.Single(_committees);

    private string Version => Convert.ToBase64String(Committee.RowVersion);

    private ExamCourse Course(CurriculumCourse course) => _campus.ExamCourses.Single(c => c.CurriculumCourseId == course.Id && c.CancelledAt is null);

    private static DataAccess.Interface.Common.IRepository<T> Empty<T>() where T : EntityBase => new List<T>().AsRepository();

    private static UserAccount Account(int id) => new() { Id = id, Status = UserAccountStatus.Active };

    private void Enter(params string[] permissions)
    {
        _campus.Allow(permissions);
        foreach (var permission in permissions)
            _campus.Access.RequireAsync(permission, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(true, [], []));
        _campus.Access.IsAllowedAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(true);
    }

    private void AddTeacher(int id, int userId, string name, Designation designation, int departmentId = Cse) => _teachers.Add(new FacultyMember
    {
        Id = id, DepartmentId = departmentId, Department = new Department { Id = departmentId, Name = departmentId == Cse ? "Computer Science" : "Business" }, Designation = designation,
        Employee = new Employee { NameEnglish = name, UserAccountId = userId, UserAccount = Account(userId) }
    });

    /// <summary>A teacher of a section, for the whole paper or for a part of it.</summary>
    private void Teach(int facultyId, CurriculumCourse course, Section? section = null, string? part = null)
    {
        section ??= _campus.SectionA;
        var offering = _campus.Offerings.Single(o => o.CurriculumCourseId == course.Id && o.SectionId == section.Id);
        var row = new OfferingTeacher { Id = _campus.Next(), OfferingId = offering.Id, Offering = offering, FacultyId = facultyId };
        if (part is not null)
            row.Duties.Add(new OfferingTeacherDuty { ComponentType = MarkComponentType.SemesterFinal, PaperPart = part });
        offering.Teachers.Add(row);
        _teaching.Add(row);
    }

    /// <summary>The rows of this test, as EF Core would fill them.</summary>
    private void Sync()
    {
        foreach (var exam in _campus.Exams)
            exam.AcademicTerm ??= _campus.Terms.Single(t => t.Id == exam.AcademicTermId);
        foreach (var committee in _committees)
        {
            (committee.Batch, committee.AcademicTerm, committee.ApprovalRecord) = (_campus.Batch, _campus.Terms.Single(t => t.Id == committee.AcademicTermId), _approval);
            foreach (var member in committee.Members)
            {
                (member.Id, member.ExamCommitteeId) = (_campus.Key(member)!.Value, committee.Id);
                Track(_members, member);
            }

            foreach (var member in _members.Where(m => m.ExamCommitteeId == committee.Id && !committee.Members.Contains(m)).ToList())
                committee.Members.Add(member);
        }

        foreach (var member in _members)
            (member.ExamCommittee, member.Faculty, member.ExternalExaminer) = (_committees.Single(c => c.Id == member.ExamCommitteeId), _teachers.Find(t => t.Id == member.FacultyId), _externals.Find(e => e.Id == member.ExternalExaminerId));
        foreach (var course in _campus.ExamCourses)
        {
            course.ExamEvent ??= _campus.Exams.Single(e => e.Id == course.ExamEventId);
            course.CurriculumCourse ??= _campus.Offerings.First(o => o.CurriculumCourseId == course.CurriculumCourseId).CurriculumCourse;
        }

        foreach (var duty in _duties)
        {
            (duty.ExamCommittee, duty.Faculty, duty.ExternalExaminer) = (_committees.Single(c => c.Id == duty.ExamCommitteeId), _teachers.Find(t => t.Id == duty.FacultyId), _externals.Find(e => e.Id == duty.ExternalExaminerId));
            duty.Section = _campus.Sections.Find(s => s.Id == duty.SectionId);
            duty.ExamCourse = _campus.ExamCourses.Find(c => c.Id == duty.ExamCourseId);
            if (duty.ExamCourse is { } course && !course.Duties.Contains(duty))
                course.Duties.Add(duty);
        }
    }

    private Task<int> FormAsync(string chairman = "F1", string[]? members = null, string external = "E1", string reference = Reference) =>
        _service.FormAsync(new FormCommitteeRequest(1, _campus.Term.Id, reference, chairman, members ?? ["F2", "F3", "F4"], external), Token);

    private Task<int> CreateExamAsync() => _events.CreateAsync(_campus.Term.Id, "SemesterFinal", Token);

    private async Task<int> PrepareAsync()
    {
        await CreateExamAsync();
        return await FormAsync();
    }

    private Task AssignAsync(string type, CurriculumCourse? course, string person, string? part = null, int? section = null) =>
        _dutyService.AssignAsync(new AssignDutyRequest(Committee.Id, Version, course is null ? null : Course(course).Id, type, part, section, person), Token);

    [Fact]
    public async Task FREXM01_The_examination_takes_the_dates_of_the_calendar_and_is_there_once()
    {
        var id = await CreateExamAsync();

        var exam = await _events.GetAsync(id, Token);
        Assert.Equal(("Semester final, January to June 2027", "Upcoming"), (exam.Name, exam.State));
        Assert.Contains(exam.Dates, d => d.Type == "ExaminationPeriod" && d.Start == new DateOnly(2027, 5, 20));
        await Assert.ThrowsAsync<BusinessRuleException>(CreateExamAsync);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _events.CreateAsync(_campus.Term.Id, "Special", Token)); // BR-21: no batch finishes here
        _campus.Clock.Now = At(2027, 5, 20);
        Assert.Equal("In progress", (await _events.GetAsync(id, Token)).State);
    }

    [Fact]
    public async Task FREXM01_The_courses_are_taken_over_in_either_order()
    {
        await FormAsync();
        Assert.Empty(_campus.ExamCourses);
        await CreateExamAsync();
        Assert.Equal([_campus.Algorithms.Id, _campus.AlgorithmsLab.Id], _campus.ExamCourses.Select(c => c.CurriculumCourseId));
        Assert.All(_campus.ExamCourses, c => Assert.Equal(Committee.Id, c.ExamCommitteeId));
    }

    [Fact]
    public async Task FREXM01_An_examination_with_entry_forms_is_not_cancelled()
    {
        await PrepareAsync();
        var exam = _campus.Exams[0];
        var version = Convert.ToBase64String(exam.RowVersion);
        _campus.Forms.Add(new ExamEntryForm { Id = 1, ExamEventId = exam.Id, StudentId = Nusrat });
        await Assert.ThrowsAsync<BusinessRuleException>(() => _events.CancelAsync(exam.Id, version, "Flood", Token));

        _campus.Forms.Clear();
        await Assert.ThrowsAsync<ConcurrencyException>(() => _events.CancelAsync(exam.Id, "AAAA", "Flood", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _events.CancelAsync(exam.Id, version, " ", Token));
        await AssignAsync("SecondExaminer", _campus.Algorithms, "E1");
        await _events.CancelAsync(exam.Id, version, "Flood", Token);
        Assert.All(_duties, d => Assert.NotNull(d.EndedAt));
        Assert.All(_campus.ExamCourses, c => Assert.NotNull(c.CancelledAt));
    }

    [Fact]
    public async Task SR04_Only_the_roles_of_the_matrix_create_examinations_and_form_committees()
    {
        Enter(Permissions.ExamScheduleView, Permissions.ExamCommitteeView);
        await Assert.ThrowsAsync<AccessDeniedException>(CreateExamAsync);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _events.CancelAsync(1, "", "x", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => FormAsync());
    }

    [Fact]
    public async Task BR30_A_committee_has_a_chairman_three_internal_members_and_an_external_one()
    {
        var id = await FormAsync();

        var committee = await _service.GetAsync(id, Token);
        Assert.True(committee.IsComplete);
        Assert.Equal(5, committee.Members.Count);
        await Assert.ThrowsAsync<BusinessRuleException>(() => FormAsync()); // one for a batch and semester
    }

    [Theory]
    [InlineData("F5", "F2,F3,F4", "E1")] // a lecturer as chairman
    [InlineData("F7", "F2,F3,F4", "E1")] // a chairman of another department
    [InlineData("F1", "F2,F3,F5", "E1")] // a lecturer without a word in the approval
    [InlineData("F1", "F2,F3,F7", "E1")] // an internal member of another department
    [InlineData("F1", "F2,F3,F4", "F6")] // an external member of the own department
    [InlineData("F1", "F2,F3,F3", "E1")]
    [InlineData("F1", "F2,F3", "E1")]
    [InlineData("F1", "F2,F3,F9", "E1")]
    public async Task BR30_A_wrong_person_gets_no_seat(string chairman, string members, string external)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => FormAsync(chairman, members.Split(','), external));
        Assert.Empty(_committees);
    }

    [Fact]
    public async Task BR30_Lecturers_sit_only_when_the_approval_says_so_and_BR41_it_needs_its_reference()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => FormAsync(reference: "CSE-EXC-2027-9999"));
        _approval.Subject = "Committee; lecturers are needed";
        await FormAsync(members: ["F2", "F3", "F5"]);
        Assert.Equal(5, Committee.Members.Count);
    }

    [Fact]
    public async Task BR42_A_member_who_leaves_is_ended_and_the_successor_is_a_new_row()
    {
        var id = await PrepareAsync();
        var old = Committee.Members.Single(m => m.FacultyId == 2);
        Task ReplaceAsync(string person, string reason = "Abroad") => _service.ReplaceAsync(new ReplaceMemberRequest(id, Version, old.Id, person, "Unavailable", reason, Reference), Token);

        await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync("F3")); // has a seat
        await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync("F6", " "));
        await AssignAsync("ThirdExaminer", _campus.Algorithms, "F6");
        await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync("F6")); // BR-31: a third examiner is no member
        await _dutyService.EndAsync(id, Version, _duties[0].Id, "Moves into the committee", Token);
        await ReplaceAsync("F6");

        Assert.Equal((CommitteeEndCause.Unavailable, "Abroad"), (old.EndCause, old.EndReason));
        Assert.Equal((old.Id, CommitteeRole.Internal), _members.Where(m => m.FacultyId == 6).Select(m => (m.ReplacesId!.Value, m.MemberRole)).Single());
        Assert.True((await _service.GetAsync(id, Token)).IsComplete);
        await Assert.ThrowsAsync<BusinessRuleException>(() => ReplaceAsync("F2")); // that seat is another person's now
    }

    [Fact]
    public async Task FREXM03_Only_the_present_chairman_of_the_committee_assigns_duties()
    {
        await PrepareAsync();
        foreach (var user in new[] { 12, 16, Outsider })
        {
            _user.UserId = user;
            await Assert.ThrowsAsync<AccessDeniedException>(() => AssignAsync("SecondExaminer", _campus.Algorithms, "E1"));
            await Assert.ThrowsAsync<AccessDeniedException>(() => _dutyService.RefreshCoursesAsync(Committee.Id, Version, Token));
        }

        _user.UserId = Head;
        await Assert.ThrowsAsync<ConcurrencyException>(() => _dutyService.AssignAsync(new AssignDutyRequest(Committee.Id, "AAAA", null, "Tabulator", null, null, "F6"), Token));
        await AssignAsync("SecondExaminer", _campus.Algorithms, "E1");
        Assert.Equal(1, Assert.Single(_duties).ExternalExaminerId);
        await _campus.Notifications.Received(1).EnqueueAsync(Arg.Is<UserAccount>(a => a.Id == Outsider), NotificationEventCodes.ExamDutyAssigned, Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR04_A_member_sees_the_committee_and_an_outsider_does_not()
    {
        var id = await PrepareAsync();
        Enter();
        _user.UserId = Outsider;
        Assert.False((await _service.GetAsync(id, Token)).CanAssign);
        _user.UserId = 16;
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(id, Token));
    }

    [Fact]
    public async Task BR31_The_first_examiner_teaches_the_scripts_and_the_second_is_somebody_else()
    {
        Teach(2, _campus.Algorithms);
        await PrepareAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("FirstExaminer", _campus.Algorithms, "F3"));
        await AssignAsync("FirstExaminer", _campus.Algorithms, "F2");
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("SecondExaminer", _campus.Algorithms, "F2"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("ThirdExaminer", _campus.Algorithms, "F3")); // a member
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("SecondExaminer", _campus.AlgorithmsLab, "F3")); // a sessional has no scripts
        await Assert.ThrowsAsync<NotFoundException>(() => _dutyService.AssignAsync(new AssignDutyRequest(Committee.Id, Version, 999, "SecondExaminer", null, null, "F3"), Token));
    }

    [Fact]
    public async Task BR32_Two_tabulators_who_examine_nothing_of_the_committee()
    {
        await PrepareAsync();
        await AssignAsync("SecondExaminer", _campus.Algorithms, "F3");
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("Tabulator", null, "F3")); // BR-43
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("Tabulator", null, "E1"));
        await AssignAsync("Tabulator", null, "F4");
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("ThirdExaminer", _campus.Algorithms, "F4"));
        await AssignAsync("Tabulator", null, "F6");
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("Tabulator", null, "F5"));
    }

    [Fact]
    public async Task FREXM03_The_course_teachers_become_setters_and_first_examiners_of_their_scripts()
    {
        _campus.AddOffering(_campus.Algorithms, _campus.SectionB);
        Teach(2, _campus.Algorithms);
        Teach(3, _campus.Algorithms, _campus.SectionB);
        await PrepareAsync();

        Assert.Equal(4, await _dutyService.AssignCourseTeachersAsync(Committee.Id, Version, Token));

        Assert.Equal([(2, _campus.SectionA.Id), (3, _campus.SectionB.Id)], _duties.Where(d => d.DutyType == ExamDutyType.FirstExaminer).Select(d => (d.FacultyId!.Value, d.SectionId!.Value)));
        Assert.Equal([2, 3], _duties.Where(d => d.DutyType == ExamDutyType.QuestionSetter).Select(d => d.FacultyId!.Value));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _dutyService.AssignCourseTeachersAsync(Committee.Id, Version, Token));
    }

    [Fact]
    public async Task BR31_A_shared_paper_has_two_parts_and_its_present_duties_end_first()
    {
        Teach(2, _campus.Algorithms);
        await PrepareAsync();
        Assert.False(Course(_campus.Algorithms).HasTwoParts);
        await AssignAsync("FirstExaminer", _campus.Algorithms, "F2");
        _teaching[0].Duties.Add(new OfferingTeacherDuty { ComponentType = MarkComponentType.SemesterFinal, PaperPart = "A" });
        Teach(3, _campus.Algorithms, part: "B");
        Assert.True((await _service.GetAsync(Committee.Id, Token)).CoursesChanged);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _dutyService.RefreshCoursesAsync(Committee.Id, Version, Token));
        await _dutyService.EndAsync(Committee.Id, Version, _duties[0].Id, "The course is shared", Token);
        await _dutyService.RefreshCoursesAsync(Committee.Id, Version, Token);

        Assert.True(Course(_campus.Algorithms).HasTwoParts);
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("FirstExaminer", _campus.Algorithms, "F2"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync("FirstExaminer", _campus.Algorithms, "F2", "B"));
        await AssignAsync("FirstExaminer", _campus.Algorithms, "F2", "A");
        Assert.Equal("The course is shared", _duties[0].EndReason); // BR-42
    }

    [Fact]
    public async Task FREXM02_A_course_that_is_no_longer_offered_leaves_and_a_new_one_joins()
    {
        await PrepareAsync();
        await AssignAsync("SecondExaminer", _campus.Algorithms, "F3");
        _campus.Offerings[0].Status = OfferingStatus.Cancelled;
        var added = _campus.AddOffering(_campus.AddCourse("CSE-2105", CourseType.Theory, 3));

        await _dutyService.RefreshCoursesAsync(Committee.Id, Version, Token);

        Assert.Equal([_campus.AlgorithmsLab.Id, added.CurriculumCourseId], _campus.ExamCourses.Where(c => c.CancelledAt is null).Select(c => c.CurriculumCourseId));
        Assert.NotNull(_duties[0].EndedAt);
        Assert.False((await _service.GetAsync(Committee.Id, Token)).CoursesChanged);
    }

    [Fact]
    public async Task FREXM03_Everybody_sees_the_own_duties()
    {
        await PrepareAsync();
        await AssignAsync("SecondExaminer", _campus.Algorithms, "E1");
        _user.UserId = Outsider;
        var mine = await _dutyService.GetMineAsync(Token);
        Assert.Equal(["CommitteeMember", "SecondExaminer"], mine.Select(d => d.Type).Order());
        Assert.All(mine, d => Assert.Equal(new DateOnly(2027, 5, 20), d.ExaminationsFrom));
        _user.UserId = 16;
        Assert.Empty(await _dutyService.GetMineAsync(Token));
    }
}
