using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Faculty;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Services.Faculty;

/// <summary>The scope checks run through the real <see cref="AccessService"/> with the permissions that FAC1 seeds.</summary>
public class EmployeeServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private const int Library = 4;
    private static readonly string Stamp = Convert.ToBase64String([1]);

    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(50, new HeldRole(Roles.Registrar));
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly IDocumentService _documents = Substitute.For<IDocumentService>();
    private readonly IReferenceDataService _reference = Substitute.For<IReferenceDataService>();
    private readonly List<Department> _departments =
    [
        new() { Id = Cse, Code = "CSE", Name = "Computer Science", IsActive = true }, new() { Id = Bba, Code = "BBA", Name = "Business", IsActive = true },
        new() { Id = 3, Code = "OLD", Name = "Closed", IsActive = false }
    ];
    private readonly List<Office> _offices = [new() { Id = Library, Code = "LIB", Name = "Library" }, new() { Id = 5, Code = "OLD", Name = "Closed", IsActive = false }];
    private readonly List<UserAccount> _accounts = [];
    private readonly List<UserRole> _userRoles = [];
    private readonly List<Employee> _employees = [];
    private readonly List<EmployeeStatusHistory> _history = [];
    private readonly List<FacultyMember> _teachers = [];
    private readonly List<FacultyQualification> _qualifications = [];
    private readonly List<Staff> _staff = [];
    private readonly List<ExternalExaminer> _externals = [];
    private readonly IRepository<Employee> _employeeRepository;
    private readonly List<RolePermission> _matrix;
    private EmployeeService _service;

    public EmployeeServiceTests()
    {
        _reference.GetDepartmentsAsync(Arg.Any<CancellationToken>()).Returns([new DepartmentDto(Cse, "CSE", "Computer Science"), new DepartmentDto(Bba, "BBA", "Business")]);
        _documents.SaveWithAsync(Arg.Any<FileUpload>(), Arg.Any<string>(), Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<UploadedDocument, Task>>()(new UploadedDocument { Id = 70 }));
        _matrix =
        [
            Grant(Roles.Registrar, RoleScopeType.University, Permissions.ProfileView), Grant(Roles.Registrar, RoleScopeType.University, Permissions.FacultyManage),
            Grant(Roles.Registrar, RoleScopeType.University, Permissions.StaffManage),
            Grant(Roles.DepartmentCoordinator, RoleScopeType.Department, Permissions.ProfileView),
            Grant(Roles.DepartmentCoordinator, RoleScopeType.Department, Permissions.FacultyManage),
            Grant(Roles.DepartmentChairman, RoleScopeType.Department, Permissions.ProfileView),
            // Not in the seed: even then a teacher reaches no department (FR-FAC-02).
            Grant(Roles.Teacher, RoleScopeType.Assignment, Permissions.ProfileView)
        ];
        _employeeRepository = _employees.AsRepository();
        _service = NewRequest();
    }

    /// <summary>A service reads the permission matrix once, as in one request of one user.</summary>
    private EmployeeService NewRequest() => new EmployeeService(
            _employeeRepository, _history.AsRepository(), _teachers.AsRepository(), _qualifications.AsRepository(), _staff.AsRepository(),
            _offices.AsRepository(), _externals.AsRepository(), _accounts.AsRepository(), _userRoles.AsRepository(), _departments.AsRepository(),
            _reference, _approvals, _documents, new AccessService(_matrix.AsRepository(), _user, new AuditContext()), _user, _clock, _unitOfWork);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRFAC01_Adds_a_teacher_with_the_status_Active_and_the_name_on_the_account()
    {
        var account = Account(1, "rahim");

        var id = await _service.CreateAsync(NewTeacher(account.Id), Token);

        var employee = _employees.Single(e => e.Id == id);
        Assert.Equal(("E-100", "Abdur Rahim", "আব্দুর রহিম", EmployeeStatus.Active),
            (employee.EmployeeReference, employee.NameEnglish, employee.NameBangla, employee.Status));
        Assert.Equal("Abdur Rahim", account.DisplayName);
        var first = Assert.Single(employee.StatusHistory);
        Assert.Equal((null, EmployeeStatus.Active, _clock.Today), (first.OldStatus, first.NewStatus, first.EffectiveDate));
        var teacher = Assert.Single(_teachers);
        Assert.Equal((Cse, Designation.AssistantProfessor, FacultyType.Guest, "Networks", true),
            (teacher.DepartmentId, teacher.Designation, teacher.FacultyType, teacher.Specialisation, teacher.IsActive));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRFAC04_Adds_a_staff_member_without_a_Bangla_name_in_an_office()
    {
        await _service.CreateAsync(NewStaff(Account(1, "karim").Id, null, Library), Token);

        var post = Assert.Single(_staff);
        Assert.Equal(("Librarian", null, Library), (post.Designation, post.DepartmentId, post.OfficeId));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(Cse, Library)]
    public async Task FRFAC04_A_staff_post_is_in_a_department_or_in_an_office(int? departmentId, int? officeId) =>
        await RefusedAsync("FR-FAC-04", () => _service.CreateAsync(NewStaff(Account(1, "karim").Id, departmentId, officeId), Token));

    [Fact]
    public async Task FRFAC03_The_employee_reference_belongs_to_one_person()
    {
        Teacher(1, Cse);

        await RefusedAsync("FR-FAC-03", () => _service.CreateAsync(NewTeacher(Account(2, "karim").Id) with { EmployeeReference = " E-1 " }, Token));
        await RefusedAsync("FR-FAC-03", () => _service.CreateAsync(NewTeacher(Account(3, "salam").Id) with { EmployeeReference = " " }, Token));
        Assert.Single(_employees);
    }

    [Fact]
    public async Task FRFAC01_Refuses_a_teacher_with_missing_or_unknown_values()
    {
        var request = NewTeacher(Account(1, "rahim").Id);

        await RefusedAsync("FR-FAC-01", () => _service.CreateAsync(request with { NameBangla = " " }, Token));
        await RefusedAsync("FR-FAC-01", () => _service.CreateAsync(request with { Teacher = request.Teacher! with { Designation = "Dean" } }, Token));
        await RefusedAsync("FR-FAC-02", () => _service.CreateAsync(request with { Teacher = request.Teacher! with { FacultyType = "20" } }, Token));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.CreateAsync(request with { Teacher = request.Teacher! with { DepartmentId = 3 } }, Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRFAC01_Offers_only_accounts_of_employees_without_a_profile()
    {
        Teacher(1, Cse);
        _externals.Add(new ExternalExaminer { Id = 1, UserAccountId = Account(2, "user external").Id });
        Hold(Account(3, "user student"), Roles.Student);
        Account(4, "user gone").Status = UserAccountStatus.Deactivated;
        Hold(Account(5, "user teacher"), Roles.Teacher);

        Assert.Equal([5], (await _service.FindAccountsAsync("user", Token)).Select(a => a.Id));
        Assert.Empty(await _service.FindAccountsAsync(" ", Token));
        foreach (var id in new[] { 1, 2, 3, 4 })
            await RefusedAsync("FR-FAC-03", () => _service.CreateAsync(NewTeacher(id), Token));
    }

    [Fact]
    public async Task SR04_A_coordinator_sees_and_adds_only_people_of_the_own_department()
    {
        Teacher(1, Cse);
        var other = Teacher(2, Bba);
        Post(3, departmentId: Cse);
        Post(4, officeId: Library);
        BeCoordinator(Cse);

        Assert.Equal([1, 3], (await _service.SearchAsync(Search(), Token)).Items.Select(e => e.Id));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(other.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenPhotoAsync(other.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.UpdateAsync(new UpdateEmployeeRequest(2, Stamp, "E-2", "X", "X"), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveTeacherPostAsync(2, Stamp, TeacherPost(Cse), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveTeacherPostAsync(1, Stamp, TeacherPost(Bba), Token)); // a transfer needs both
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveTeacherPostAsync(4, Stamp, TeacherPost(Cse), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ChangeStatusAsync(Status(2, "OnLeave"), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveQualificationAsync(Degree(2), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CreateAsync(NewTeacher(Account(9, "new").Id, Bba), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CreateAsync(NewStaff(9, Cse, null), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

        await _service.CreateAsync(NewTeacher(9), Token);
    }

    [Fact]
    public async Task UI39_The_list_offers_Edit_only_for_people_the_user_may_change()
    {
        Teacher(1, Cse);
        Post(2, departmentId: Cse);
        Post(3, officeId: Library);
        Assert.Equal([1, 2, 3], await EditableAsync());

        BeCoordinator(Cse); // manages teachers, not staff
        Assert.Equal([1], await EditableAsync());

        Be(_user.UserId, new HeldRole(Roles.DepartmentChairman, Cse)); // may only look
        Assert.Empty(await EditableAsync());
        Assert.NotEmpty((await _service.SearchAsync(Search(), Token)).Items);

        async Task<IEnumerable<int>> EditableAsync() =>
            (await _service.SearchAsync(Search(), Token)).Items.Where(e => e.MayEdit).Select(e => e.Id).Order();
    }

    [Fact]
    public async Task FRFAC02_A_teacher_sees_only_the_own_profile_and_no_list_of_others()
    {
        Teacher(1, Cse);
        Teacher(2, Cse);
        Be(1, new HeldRole(Roles.Teacher));

        Assert.Empty((await _service.SearchAsync(Search(), Token)).Items);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(2, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.FindAccountsAsync("a", Token));
        var own = await _service.GetOwnAsync(Token);
        Assert.Equal((1, true, false, false, false, false),
            (own!.Id, own.Rights.IsOwn, own.Rights.MayChangeProfile, own.Rights.MayChangeTeaching, own.Rights.MayChangeStaffPost, own.Rights.MayChangeStatus));
    }

    [Theory]
    [InlineData("FullTime", false)]
    [InlineData("PartTime", true)]
    [InlineData("Guest", true)]
    public async Task FRFAC02_The_type_is_stored_and_shows_the_limits(string type, bool limited)
    {
        Teacher(1, Cse);

        await _service.SaveTeacherPostAsync(1, Stamp, TeacherPost(Cse) with { FacultyType = type }, Token);

        var teacher = (await _service.GetAsync(1, Token)).Teacher!;
        Assert.Equal((type, limited), (teacher.FacultyType, teacher.IsLimited));
    }

    [Fact]
    public async Task BR43_Nobody_changes_the_own_post_type_designation_or_status()
    {
        Teacher(50, Cse);
        Account(51, "free");

        await RefusedAsync("BR-43", () => _service.SaveTeacherPostAsync(50, Stamp, TeacherPost(Cse) with { Designation = "Professor" }, Token));
        await RefusedAsync("BR-43", () => _service.SaveTeacherPostAsync(50, Stamp, TeacherPost(Cse) with { FacultyType = "Guest" }, Token));
        await RefusedAsync("BR-43", () => _service.SaveTeacherPostAsync(50, Stamp, TeacherPost(Bba), Token));
        await RefusedAsync("BR-43", () => _service.SaveStaffPostAsync(50, Stamp, new StaffPostRequest("Officer", null, Library), Token));
        await RefusedAsync("BR-43", () => _service.ChangeStatusAsync(Status(50, "OnLeave"), Token));
        await RefusedAsync("BR-43", () => _service.CorrectStatusDateAsync(new CorrectStatusDateRequest(50, Stamp, 50, _clock.Today, "x"), Token));
        _user.UserId = 51;
        await RefusedAsync("BR-43", () => _service.CreateAsync(NewTeacher(51), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

        _user.UserId = 50;
        await _service.SaveTeacherPostAsync(50, Stamp, TeacherPost(Cse) with { Specialisation = "Compilers" }, Token);
        Assert.Equal("Compilers", _teachers.Single().Specialisation);
    }

    [Fact]
    public async Task FAC1_With_two_posts_the_coordinator_changes_only_the_post_as_a_teacher()
    {
        Teacher(1, Cse);
        _staff.Add(new Staff { Id = 1, EmployeeId = 1, Employee = _employees[0], Designation = "Officer", OfficeId = Library, Office = _offices[0] });
        BeCoordinator(Cse);

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.UpdateAsync(new UpdateEmployeeRequest(1, Stamp, "E-1", "X", "X"), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ChangeStatusAsync(Status(1, "OnLeave"), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SavePhotoAsync(1, Stamp, new FileUpload("a.png", [1]), Token));
        await _service.SaveTeacherPostAsync(1, Stamp, TeacherPost(Cse) with { Designation = "Professor" }, Token);

        Assert.Equal(Designation.Professor, _teachers.Single().Designation);
        var rights = (await _service.GetAsync(1, Token)).Rights;
        Assert.Equal((false, true, false, false), (rights.MayChangeProfile, rights.MayChangeTeaching, rights.MayChangeStaffPost, rights.MayChangeStatus));
    }

    [Fact]
    public async Task FRFAC04_One_post_may_end_while_the_person_keeps_the_other()
    {
        Teacher(1, Cse);

        await RefusedAsync("FR-FAC-04", () => _service.SaveTeacherPostAsync(1, Stamp, TeacherPost(Cse) with { IsActive = false }, Token));
        await _service.SaveStaffPostAsync(1, Stamp, new StaffPostRequest("Officer", null, Library), Token);
        await _service.SaveTeacherPostAsync(1, Stamp, TeacherPost(Cse) with { IsActive = false }, Token);
        await RefusedAsync("FR-FAC-04", () => _service.SaveStaffPostAsync(1, Stamp, new StaffPostRequest("Officer", null, Library, false), Token));

        Assert.Equal((false, true), (_teachers.Single().IsActive, _staff.Single().IsActive));
    }

    [Fact]
    public async Task FRFAC01_Changes_reference_and_names_also_on_the_account()
    {
        var employee = Teacher(1, Cse);

        await _service.UpdateAsync(new UpdateEmployeeRequest(1, Stamp, "E-9", " Rahim Uddin ", "রহিম"), Token);

        Assert.Equal(("E-9", "Rahim Uddin", "রহিম"), (employee.EmployeeReference, employee.NameEnglish, employee.NameBangla));
        Assert.Equal("Rahim Uddin", _accounts.Single().DisplayName);
        await RefusedAsync("FR-FAC-01", () => _service.UpdateAsync(new UpdateEmployeeRequest(1, Stamp, "E-9", "Rahim Uddin", null), Token));
    }

    [Fact]
    public async Task FRFAC01_Keeps_qualifications_and_never_deletes_one()
    {
        Teacher(1, Cse);

        await _service.SaveQualificationAsync(Degree(1), Token);
        var line = Assert.Single(_qualifications);
        Assert.Equal((1, "PhD", null, "BUET", (short?)2019, true), (line.FacultyId, line.Degree, line.Subject, line.Institution, line.AwardedYear, line.IsActive));

        await RefusedAsync("FR-FAC-01", () => _service.SaveQualificationAsync(Degree(1), Token)); // twice
        await RefusedAsync("FR-FAC-01", () => _service.SaveQualificationAsync(Degree(1) with { Subject = "CSE", AwardedYear = 1949 }, Token));
        await RefusedAsync("FR-FAC-01", () => _service.SaveQualificationAsync(Degree(1) with { Subject = "CSE", AwardedYear = 2028 }, Token));
        await _service.SaveQualificationAsync(Degree(1) with { QualificationId = line.Id, IsActive = false }, Token);
        Assert.False(Assert.Single(_qualifications).IsActive);
    }

    [Fact]
    public async Task FRFAC09_A_status_change_adds_an_entry_with_its_order()
    {
        var employee = Teacher(1, Cse);
        _approvals.RequireAsync("reg-ord-2027-0001", ApprovalTypeCodes.OtherOrder, Cse, null, Arg.Any<CancellationToken>()).Returns(33);

        await _service.ChangeStatusAsync(Status(1, "OnLeave") with { OrderReferenceNo = "reg-ord-2027-0001" }, Token);

        Assert.Equal(EmployeeStatus.OnLeave, employee.Status);
        var entry = _history.Single(h => h.OldStatus is not null);
        Assert.Equal((EmployeeStatus.Active, EmployeeStatus.OnLeave, _clock.Today, "Study leave", 33),
            (entry.OldStatus, entry.NewStatus, entry.EffectiveDate, entry.Reason, entry.ApprovalRecordId));
        _employeeRepository.Received(1).Update(employee); // SR-12: the employee carries the RowVersion
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await RefusedAsync("FR-FAC-09", () => _service.ChangeStatusAsync(Status(1, "OnLeave"), Token));
        await RefusedAsync("FR-FAC-09", () => _service.ChangeStatusAsync(Status(1, "Sleeping"), Token));
    }

    [Fact]
    public async Task BR42_A_wrong_date_is_replaced_and_the_wrong_entry_stays()
    {
        Teacher(1, Cse);

        await _service.CorrectStatusDateAsync(new CorrectStatusDateRequest(1, Stamp, 1, new DateOnly(2020, 7, 1), "Joined earlier"), Token);

        Assert.Equal(2, _history.Count);
        Assert.Equal((1, null, EmployeeStatus.Active, new DateOnly(2020, 7, 1)),
            (_history[1].CorrectsId, _history[1].OldStatus, _history[1].NewStatus, _history[1].EffectiveDate));
        Assert.Equal([(1, true), (2, false)], (await _service.GetAsync(1, Token)).History.Select(h => (h.Id, h.IsCorrected)));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.CorrectStatusDateAsync(new CorrectStatusDateRequest(1, Stamp, 99, new DateOnly(2020, 7, 1), "x"), Token));
    }

    [Fact]
    public async Task FRFAC01_The_reason_of_a_status_is_shown_only_to_those_who_change_it_and_to_the_person()
    {
        Teacher(1, Cse);
        await _service.ChangeStatusAsync(Status(1, "OnLeave"), Token);
        Assert.Equal("Study leave", (await _service.GetAsync(1, Token)).History[0].Reason);

        Be(50, new HeldRole(Roles.DepartmentChairman, Cse));
        Assert.Null((await _service.GetAsync(1, Token)).History[0].Reason);
        _user.UserId = 1;
        Assert.Equal("Study leave", (await _service.GetOwnAsync(Token))!.History[0].Reason);
    }

    [Fact]
    public async Task FRFAC01_Stores_and_opens_the_photo()
    {
        var employee = Teacher(1, Cse);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.OpenPhotoAsync(1, Token));

        await _service.SavePhotoAsync(1, Stamp, new FileUpload("me.jpg", [1]), Token);
        Assert.Equal(70, employee.PhotoDocument!.Id);
        await _documents.Received(1).SaveWithAsync(Arg.Any<FileUpload>(), DocumentCategoryCodes.Photo, Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>());

        employee.PhotoDocumentId = 70;
        await _service.OpenPhotoAsync(1, Token);
        await _documents.Received(1).OpenAsync(70, "Photo of Person 1 (E-1)", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR12_Refuses_every_outdated_change()
    {
        Teacher(1, Cse);

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.UpdateAsync(new UpdateEmployeeRequest(1, "old", "E-1", "X", "X"), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveTeacherPostAsync(1, "old", TeacherPost(Cse), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveStaffPostAsync(1, "old", new StaffPostRequest("Officer", null, Library), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveQualificationAsync(Degree(1) with { RowVersion = "old" }, Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.ChangeStatusAsync(Status(1, "Left") with { RowVersion = "old" }, Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SavePhotoAsync(1, "old", new FileUpload("a.png", [1]), Token));
    }

    [Fact]
    public async Task FRFAC01_Lists_people_by_name_with_filters()
    {
        Teacher(1, Cse);
        Teacher(2, Bba).Status = EmployeeStatus.Left;
        Post(3, officeId: Library);

        Assert.Equal([1, 2, 3], (await _service.SearchAsync(Search(), Token)).Items.Select(e => e.Id));
        Assert.Equal([1, 2], (await _service.SearchAsync(Search() with { Post = "Teacher" }, Token)).Items.Select(e => e.Id));
        Assert.Equal([3], (await _service.SearchAsync(Search() with { Post = "Staff" }, Token)).Items.Select(e => e.Id));
        Assert.Equal([2], (await _service.SearchAsync(Search() with { DepartmentId = Bba }, Token)).Items.Select(e => e.Id));
        Assert.Equal([2], (await _service.SearchAsync(Search() with { Status = "Left" }, Token)).Items.Select(e => e.Id));
        Assert.Equal([1], (await _service.SearchAsync(Search() with { Text = " E-1 " }, Token)).Items.Select(e => e.Id));
        Assert.Empty((await _service.SearchAsync(Search() with { FacultyType = "Guest" }, Token)).Items);
    }

    [Fact]
    public async Task SR04_The_forms_offer_only_what_the_user_may_choose()
    {
        var registrar = await _service.GetChoicesAsync(Token);
        Assert.Equal((2, 2, 1), (registrar.TeachingDepartments.Count, registrar.StaffDepartments.Count, registrar.Offices.Count));

        BeCoordinator(Cse);
        var coordinator = await _service.GetChoicesAsync(Token);
        Assert.Equal([Cse], coordinator.TeachingDepartments.Select(d => d.Id));
        Assert.Equal((true, false, 1), (coordinator.MayAddTeacher, coordinator.MayAddStaff, coordinator.ViewDepartments.Count));
    }

    private void BeCoordinator(int departmentId) => Be(_user.UserId, new HeldRole(Roles.DepartmentCoordinator, departmentId));

    private void Be(int? userId, params HeldRole[] roles)
    {
        _user.UserId = userId;
        _user.HeldRoles = roles;
        _service = NewRequest();
    }

    private static EmployeeSearchRequest Search() => new(null, null, null, null, null, 1);

    private static CreateEmployeeRequest NewTeacher(int accountId, int departmentId = Cse) => new(accountId, " E-100 ", " Abdur Rahim ", "আব্দুর রহিম",
        new TeacherPostRequest(departmentId, "AssistantProfessor", "Guest", " Networks "), null);

    private static CreateEmployeeRequest NewStaff(int accountId, int? departmentId, int? officeId) =>
        new(accountId, "S-100", "Karim", null, null, new StaffPostRequest("Librarian", departmentId, officeId));

    private static TeacherPostRequest TeacherPost(int departmentId) => new(departmentId, "Lecturer", "FullTime", null);

    private static SaveQualificationRequest Degree(int employeeId) => new(employeeId, Stamp, null, " PhD ", " ", "BUET", 2019, true);

    private ChangeStatusRequest Status(int employeeId, string status) => new(employeeId, Stamp, status, _clock.Today, " Study leave ", null);

    private static async Task RefusedAsync(string ruleId, Func<Task> action) =>
        Assert.Equal(ruleId, (await Assert.ThrowsAsync<BusinessRuleException>(action)).RuleId);

    private UserAccount Account(int id, string userName)
    {
        var account = new UserAccount { Id = id, UserName = userName, DisplayName = userName, Status = UserAccountStatus.Active };
        _accounts.Add(account);
        return account;
    }

    private void Hold(UserAccount account, string role) => _userRoles.Add(new UserRole
    {
        Id = _userRoles.Count + 1, UserAccountId = account.Id, Role = new Role { Code = role }, StartDate = _clock.Today
    });

    /// <summary>The ID is also that of the account, the first status entry and, for a teacher, the faculty row.</summary>
    private Employee Person(int id)
    {
        Account(id, $"user{id}");
        var employee = new Employee { Id = id, UserAccountId = id, EmployeeReference = $"E-{id}", NameEnglish = $"Person {id}", NameBangla = "নাম", RowVersion = [1] };
        _employees.Add(employee);
        _history.Add(new EmployeeStatusHistory { Id = id, EmployeeId = id, Employee = employee, NewStatus = EmployeeStatus.Active, EffectiveDate = new DateOnly(2027, 1, 1) });
        return employee;
    }

    private Employee Teacher(int id, int departmentId)
    {
        var employee = Person(id);
        _teachers.Add(new FacultyMember
        {
            Id = id, EmployeeId = id, Employee = employee, DepartmentId = departmentId, Department = _departments.Single(d => d.Id == departmentId)
        });
        return employee;
    }

    private void Post(int id, int? departmentId = null, int? officeId = null) => _staff.Add(new Staff
    {
        Id = id, EmployeeId = id, Employee = Person(id), Designation = "Officer", DepartmentId = departmentId, OfficeId = officeId,
        Department = _departments.SingleOrDefault(d => d.Id == departmentId), Office = _offices.SingleOrDefault(o => o.Id == officeId)
    });

    private static RolePermission Grant(string role, RoleScopeType scope, string permission) => new()
    {
        Role = new Role { Code = role, ScopeType = scope }, Permission = new Permission { Code = permission }, IsAllowed = true
    };
}
