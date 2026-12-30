using NSubstitute;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Faculty;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using static UA.Facade.Tests.Fakes.TeachingCampus;

namespace UA.Facade.Tests.Services.Faculty;

/// <summary>FR-FAC-10: the mentor of a section.</summary>
public class MentorServiceTests
{
    private readonly TeachingCampus _teaching = new();
    private readonly List<MentorAssignment> _mentors = [];
    private readonly MentorService _service;
    private string _version = "";

    public MentorServiceTests()
    {
        Campus.Allow(Permissions.MentorManage);
        Campus.SectionA.RowVersion = [5];
        _version = VersionOf(Campus.SectionA);
        Campus.Saving = () =>
        {
            foreach (var mentor in _mentors)
            {
                mentor.Faculty ??= _teaching.Teacher(mentor.FacultyId);
                if (!Campus.SectionA.Mentors.Contains(mentor))
                    Campus.SectionA.Mentors.Add(mentor);
            }
        };
        _service = new MentorService(Campus.Sections.AsRepository(), _mentors.AsRepository(), _teaching.Teachers.AsRepository(), Campus.Access, Campus.Clock, Campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Campus Campus => _teaching.Campus;

    private Task AssignAsync(int teacher, string? reason = null) => _service.AssignAsync(Campus.SectionA.Id, _version, teacher, reason, Token);

    [Fact]
    public async Task FRFAC10_A_section_has_one_mentor_and_a_change_keeps_the_earlier_one()
    {
        await AssignAsync(Sultana);
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync(Sultana, "The same person"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync(Karim)); // no reason
        await AssignAsync(Karim, " Goes on leave ");

        Assert.Equal(["Goes on leave", null], _mentors.Select(m => m.EndReason));
        Assert.Equal(Karim, _mentors.Single(m => m.EndedAt is null).FacultyId);
        var page = await _service.GetAsync(Campus.SectionA.Id, Token);
        Assert.Equal(("Mr. Karim", "Dr. Sultana"), (page.Section.MentorName, Assert.Single(page.Past).Name));
        Assert.Equal(["Dr. Sultana"], page.Choices.Select(c => c.Name));
    }

    [Fact]
    public async Task FRFAC10_A_mentor_is_a_full_time_teacher_of_the_own_department()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync(Dipa));
        _teaching.Teacher(Karim).FacultyType = FacultyType.PartTime;
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync(Karim));
        _teaching.Teacher(Sultana).Employee.Status = EmployeeStatus.OnLeave;
        Assert.Equal("FR-FAC-09", (await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync(Sultana))).RuleId);
        Assert.Empty(_mentors);
    }

    [Fact]
    public async Task FRFAC10_The_work_of_a_mentor_ends_with_a_reason()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.EndAsync(Campus.SectionA.Id, _version, "Nobody is there", Token));
        await AssignAsync(Sultana);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.EndAsync(Campus.SectionA.Id, _version, " ", Token));
        await _service.EndAsync(Campus.SectionA.Id, _version, "Study leave", Token);
        Assert.NotNull(_mentors[0].EndedAt);
    }

    [Fact]
    public async Task BR42_The_mentors_of_an_archived_batch_stay()
    {
        Campus.Batch.ArchivedAt = At(2027, 1, 1);
        await Assert.ThrowsAsync<BusinessRuleException>(() => AssignAsync(Sultana));
    }

    [Fact]
    public async Task SR12_SR04_An_old_page_or_another_department_changes_nothing()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.AssignAsync(Campus.SectionA.Id, "b2xk", Sultana, null, Token));
        Campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => AssignAsync(Sultana));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(Campus.SectionA.Id, Token));
    }
}

/// <summary>FR-FAC-06: the external examiners, who have an account and nothing else.</summary>
public class ExternalExaminerServiceTests
{
    private const int Free = 90;
    private static readonly SaveExternalExaminerRequest Request = new(" Prof. Farida Akter ", "Professor", "University of Rajshahi", "Computer Science", false);

    private readonly Campus _campus = new();
    private readonly List<ExternalExaminer> _externals = [];
    private readonly List<Employee> _employees = [new() { Id = 1, UserAccountId = 91 }];
    private readonly List<UserRole> _roles = [];
    private readonly List<ActingAppointment> _appointments = [];
    private readonly List<ExamDuty> _duties = [];
    private readonly List<UserAccount> _accounts =
    [
        new() { Id = Free, UserName = "farida.akter", DisplayName = "Farida Akter", Status = UserAccountStatus.Active },
        new() { Id = 91, UserName = "farida.staff", DisplayName = "Farida Staff", Status = UserAccountStatus.Active },
        new() { Id = NusratUser, UserName = Nusrat, DisplayName = "Nusrat Jahan", Status = UserAccountStatus.Active }
    ];

    private readonly ExternalExaminerService _service;

    public ExternalExaminerServiceTests()
    {
        _campus.Allow(Permissions.ExternalManage);
        _campus.Saving = () =>
        {
            foreach (var row in _externals)
                (row.UserAccount, row.RowVersion) = (_accounts.Single(a => a.Id == row.UserAccountId), [2]);
        };
        _service = new ExternalExaminerService(_externals.AsRepository(), _employees.AsRepository(), _campus.Students.AsRepository(), _accounts.AsRepository(), _roles.AsRepository(), _appointments.AsRepository(),
            _duties.AsRepository(), Empty<ExamCommitteeMember>(), _campus.Access, _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRFAC06_The_register_keeps_the_person_and_the_account_shows_the_name()
    {
        var id = await _service.AddAsync(Free, Request, Token);

        var row = await _service.GetAsync(id, Token);
        Assert.Equal(("Prof. Farida Akter", "Professor", true), (row.Name, row.Designation, row.IsActive));
        Assert.Equal("Prof. Farida Akter", _accounts[0].DisplayName);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(Free, Request, Token)); // one profile for each account
    }

    [Theory]
    [InlineData(91)]
    [InlineData(NusratUser)]
    [InlineData(999)]
    public async Task FRFAC06_The_account_of_an_employee_or_a_student_is_not_an_external(int accountId) =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(accountId, Request, Token));

    [Fact]
    public async Task FRFAC06_An_account_with_a_role_an_acting_appointment_or_a_lock_is_not_free()
    {
        _roles.Add(new UserRole { UserAccountId = Free, StartDate = new(2026, 1, 1) });
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(Free, Request, Token));
        _roles[0].EndDate = new(2027, 1, 2); // yesterday
        Assert.Equal([Free], (await _service.FindAccountsAsync("farida", Token)).Select(a => a.Id));

        _appointments.Add(new ActingAppointment { UserAccountId = Free, StartDate = new(2027, 1, 1), EndDate = new(2027, 1, 3) });
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(Free, Request, Token));
        _appointments.Clear();
        _accounts[0].Status = UserAccountStatus.Deactivated;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(Free, Request, Token));
    }

    [Fact]
    public async Task FRFAC06_Every_field_is_needed()
    {
        foreach (var request in new[] { Request with { Name = " " }, Request with { University = "" }, Request with { DepartmentName = " " }, Request with { Designation = "7" } })
            await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(Free, request, Token));
        Assert.Empty(_externals);
    }

    [Fact]
    public async Task FRFAC06_A_change_needs_the_latest_page_and_an_inactive_examiner_stays_on_the_list()
    {
        var id = await _service.AddAsync(Free, Request, Token);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(id, "b2xk", Request, Token));

        _duties.Add(new ExamDuty { ExternalExaminerId = id });
        _duties.Add(new ExamDuty { ExternalExaminerId = id, EndedAt = At(2027, 1, 1) });
        await _service.SaveAsync(id, VersionOf(_externals[0]), Request with { University = "University of Khulna" }, Token);
        var row = Assert.Single((await _service.SearchAsync("Khulna", 1, Token)).Items);
        Assert.Equal((false, 1), (row.IsActive, row.Duties));
    }

    [Fact]
    public async Task SR04_Only_the_office_with_the_permission_sees_the_register()
    {
        _campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(null, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.AddAsync(Free, Request, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.FindAccountsAsync("a", Token));
    }
}
