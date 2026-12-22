using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Tests.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Framework.Security;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.DataAccess.Tests.Faculty;

/// <summary>
/// The migrated database matches docs/database/schema/06-faculty-staff.md (FAC1). Every test works in a transaction that is
/// rolled back, so the tests leave no rows behind.
/// </summary>
[Collection("Audit log")]
public sealed class Fac1Tests(SqlServerFixture fixture) : IAsyncLifetime
{
    private const int Cse = 1;

    private readonly FixedClock _clock = new();
    private readonly FakeUser _currentUser = new();
    private UniversityAutomationDbContext _context = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string> Tables =>
    [
        "fac.Employee", "fac.EmployeeStatusHistory", "fac.Faculty", "fac.FacultyQualification", "fac.Office", "fac.Staff",
        "fac.ExternalExaminer"
    ];

    public async ValueTask InitializeAsync()
    {
        _context = fixture.CreateContext(_clock, _currentUser);
        await _context.Database.BeginTransactionAsync(Token);
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task Table_exists_with_its_primary_key(string table) =>
        Assert.Equal(1, await _context.Database.SqlQuery<int>(
            $"SELECT COUNT(*) AS Value FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID({table})").SingleAsync(Token));

    [Fact]
    public async Task FRFAC04_Seed_has_the_six_offices() =>
        Assert.Equal(["ACC", "COE", "HALL", "IT", "LIB", "REG"], await _context.Offices.Select(o => o.Code).OrderBy(c => c).ToListAsync(Token));

    [Fact]
    public async Task Seed_lets_the_controllers_office_keep_external_examiners()
    {
        var roles = await _context.RolePermissions.Where(p => p.Permission.Code == Permissions.ExternalManage && p.IsAllowed)
            .Select(p => p.Role.Code).OrderBy(c => c).ToListAsync(Token);

        Assert.Equal([Roles.ControllerOfExaminations, Roles.ExamOfficeStaff], roles);
    }

    [Fact]
    public async Task FRFAC01_Teacher_with_status_history_and_qualification_round_trips()
    {
        var employee = await NewEmployeeAsync("EMP-0001");
        employee.NameBangla = "মুশফিকুর রহমান";
        employee.StatusHistory.Add(new EmployeeStatusHistory { NewStatus = EmployeeStatus.Active, EffectiveDate = _clock.Today });
        var faculty = new FacultyMember
        {
            Employee = employee, DepartmentId = Cse, Designation = Designation.AssistantProfessor, FacultyType = FacultyType.FullTime
        };
        faculty.Qualifications.Add(new FacultyQualification { Degree = "PhD", Subject = "Computer Science", Institution = "BUET", AwardedYear = 2019 });
        await SaveAsync(faculty);

        var saved = await _context.Faculties.AsNoTracking().Include(f => f.Employee).ThenInclude(e => e.StatusHistory)
            .Include(f => f.Qualifications).SingleAsync(f => f.Id == faculty.Id, Token);
        Assert.Equal("মুশফিকুর রহমান", saved.Employee.NameBangla);
        Assert.Equal(EmployeeStatus.Active, saved.Employee.Status);
        Assert.True(saved.IsActive);
        Assert.Null(Assert.Single(saved.Employee.StatusHistory).OldStatus);
        Assert.Equal("PhD", Assert.Single(saved.Qualifications).Degree);
    }

    [Fact]
    public async Task FRFAC03_The_employee_reference_is_unique()
    {
        await SaveAsync(await NewEmployeeAsync("EMP-0002"));

        await AssertRefusedAsync("UX_Employee_EmployeeReference", await NewEmployeeAsync("EMP-0002"));
    }

    [Fact]
    public async Task FRFAC09_A_status_change_needs_a_new_status_and_the_first_row_is_made_once()
    {
        var employee = await NewEmployeeAsync("EMP-0003");
        employee.StatusHistory.Add(new EmployeeStatusHistory { NewStatus = EmployeeStatus.Active, EffectiveDate = _clock.Today });
        await SaveAsync(employee);

        await AssertRefusedAsync("CK_EmployeeStatusHistory_Change", new EmployeeStatusHistory
        {
            EmployeeId = employee.Id, OldStatus = EmployeeStatus.Active, NewStatus = EmployeeStatus.Active, EffectiveDate = _clock.Today
        });
        await AssertRefusedAsync("UX_EmployeeStatusHistory_First",
            new EmployeeStatusHistory { EmployeeId = employee.Id, NewStatus = EmployeeStatus.OnLeave, EffectiveDate = _clock.Today });
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task FRFAC04_A_staff_post_is_in_a_department_or_an_office_never_both(bool inDepartment, bool inOffice)
    {
        var employee = await NewEmployeeAsync("EMP-0004");

        await AssertRefusedAsync("CK_Staff_Place", new Staff
        {
            Employee = employee, Designation = "Section Officer", DepartmentId = inDepartment ? Cse : null, OfficeId = inOffice ? 1 : null
        });
    }

    [Fact]
    public async Task FRFAC01_A_degree_without_subject_is_entered_once()
    {
        var faculty = new FacultyMember
        {
            Employee = await NewEmployeeAsync("EMP-0005"), DepartmentId = Cse, Designation = Designation.Lecturer, FacultyType = FacultyType.Guest
        };
        faculty.Qualifications.Add(new FacultyQualification { Degree = "MBA", Institution = "IBA" });
        await SaveAsync(faculty);

        await AssertRefusedAsync("UX_FacultyQualification", new FacultyQualification { FacultyId = faculty.Id, Degree = "MBA", Institution = "IBA" });
    }

    [Fact]
    public async Task FRFAC06_External_examiner_round_trips_and_has_one_account()
    {
        var account = NewAccount();
        await SaveAsync(new ExternalExaminer
        {
            UserAccount = account, NameEnglish = "Dr. Rahman", Designation = Designation.Professor, University = "University of Dhaka",
            DepartmentName = "Computer Science and Engineering"
        });

        Assert.True(await _context.ExternalExaminers.AnyAsync(e => e.UserAccountId == account.Id && e.IsActive, Token));
        await AssertRefusedAsync("UX_ExternalExaminer_UserAccountId", new ExternalExaminer
        {
            UserAccountId = account.Id, NameEnglish = "Dr. Rahman", Designation = Designation.Professor, University = "University of Dhaka",
            DepartmentName = "CSE"
        });
    }

    [Fact]
    public async Task BR42_A_profile_cannot_be_deleted()
    {
        var employee = await NewEmployeeAsync("EMP-0006");
        await SaveAsync(employee);

        _context.Remove(await _context.Employees.SingleAsync(e => e.Id == employee.Id, Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
    }

    private static UserAccount NewAccount()
    {
        var name = Guid.NewGuid().ToString("N");
        return new UserAccount { UserName = name, DisplayName = name, Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid() };
    }

    private static Task<Employee> NewEmployeeAsync(string reference) =>
        Task.FromResult(new Employee { EmployeeReference = reference, UserAccount = NewAccount(), NameEnglish = "Mushfiqur Rahman" });

    private async Task SaveAsync(object entity)
    {
        _context.Add(entity);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();
    }

    /// <summary>The database refuses the row and names the constraint. The transaction stays usable.</summary>
    private async Task AssertRefusedAsync(string constraint, object entity)
    {
        _context.Add(entity);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync(Token));
        Assert.Contains(constraint, exception.InnerException!.Message, StringComparison.Ordinal);
        _context.ChangeTracker.Clear();
    }
}
