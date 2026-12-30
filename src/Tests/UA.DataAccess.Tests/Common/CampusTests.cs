using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Entities.Finance;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.DataAccess.Tests.Common;

/// <summary>
/// A batch of CSE in its first semester (2027, Semester 1): one section, one theory course, one teacher and one student with a ledger. Every test works in a
/// transaction that is rolled back, so the tests leave no rows behind.
/// </summary>
public abstract class CampusTests(SqlServerFixture fixture) : IAsyncLifetime
{
    protected const int Cse = 1;
    protected const string StudentId = "27101001";

    /// <summary>The seeded theory scheme of CSE, and the version with the same ID.</summary>
    protected const int TheoryScheme = 1;

    private const int CseProgram = 1;

    protected FixedClock Clock { get; } = new();

    protected UniversityAutomationDbContext Context { get; private set; } = null!;

    protected AcademicTerm Term { get; private set; } = null!;

    protected Section Section { get; private set; } = null!;

    protected Offering Offering { get; private set; } = null!;

    protected FacultyMember Teacher { get; private set; } = null!;

    protected LedgerAccount Account { get; private set; } = null!;

    protected static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Context = fixture.CreateContext(Clock, new FakeUser());
        await Context.Database.BeginTransactionAsync(Token);
        var version = new CurriculumVersion { ProgramId = CseProgram, VersionNo = 902, EffectiveFromYear = 2027 };
        Term = new AcademicTerm { CalendarYear = 2027, SemesterNo = 1 };
        Section = new Section { Batch = new Batch { ProgramId = CseProgram, AdmissionYear = 2027, Seats = 120, CurriculumVersion = version }, Name = "A", Capacity = 40, RollFrom = 1, RollTo = 40 };
        Offering = new Offering { AcademicTerm = Term, Section = Section, CurriculumCourse = NewCourse(version, "CSE 1901"), MarkSchemeVersionId = TheoryScheme };
        Teacher = NewTeacher("EMP-9001");
        var student = new Student
        {
            StudentId = StudentId, UserAccount = NewAccount(), AdmissionBatch = Section.Batch, Section = Section, AdmissionDate = Clock.Today, EarlierReadmissions = 0, NameEnglish = "Rahim Uddin",
            FatherName = "Karim Uddin", MotherName = "Fatema Begum", DateOfBirth = new DateOnly(2008, 5, 1), Gender = Gender.Male,
            ImportBatch = new ImportBatch { ImportType = ImportType.Student, Status = ImportStatus.Validated, SourceDocument = await NewDocumentAsync() }
        };
        Account = new LedgerAccount { Student = student };
        Context.AddRange(Offering, Teacher, Account);
        await Context.SaveChangesAsync(Token);
        Context.ChangeTracker.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected static CurriculumCourse NewCourse(CurriculumVersion version, string code) => new()
    {
        CurriculumVersion = version, Course = new Course { DepartmentId = Cse, Code = code }, YearNo = 1, SemesterNo = 1, Title = "Structured Programming", Credits = 3.0m, CourseType = CourseType.Theory,
        MarkSchemeId = TheoryScheme
    };

    protected static FacultyMember NewTeacher(string reference) => new()
    {
        Employee = new Employee { EmployeeReference = reference, UserAccount = NewAccount(), NameEnglish = "Dr. Rahman" }, DepartmentId = Cse, Designation = Designation.Professor,
        FacultyType = FacultyType.FullTime
    };

    protected static UserAccount NewAccount()
    {
        var name = Guid.NewGuid().ToString("N");
        return new UserAccount { UserName = name, DisplayName = name, Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid() };
    }

    protected Registration NewRegistration() => new()
    {
        StudentId = StudentId, AcademicTermId = Term.Id, SectionId = Section.Id, Status = RegistrationStatus.Confirmed, SubmittedAt = Clock.Now, ConfirmedAt = Clock.Now,
        Courses = { new RegistrationCourse { AcademicTermId = Term.Id, OfferingId = Offering.Id } }
    };

    protected async Task<UploadedDocument> NewDocumentAsync() => new()
    {
        DocumentCategoryId = await Context.DocumentCategories.Where(c => c.Code == "CertificateScan").Select(c => c.Id).SingleAsync(Token), ContentType = "image/jpeg", FileName = "file.jpg",
        StorageKey = Guid.NewGuid().ToString("N"), SizeBytes = 1, Sha256 = new string('0', 64)
    };

    protected async Task<int> NewApprovalAsync(int serial)
    {
        var approval = new ApprovalRecord
        {
            ReferenceNo = $"CSE-CUR-2027-{serial:0000}", ApprovalTypeId = 1, ApprovingBodyId = 2, DecisionDate = Clock.Today, Subject = "Test", Scope = ApprovalScope.University
        };
        await SaveAsync(approval);
        return approval.Id;
    }

    protected Task<List<string>> AllowedRolesAsync(string permission) =>
        Context.RolePermissions.Where(p => p.Permission.Code == permission && p.IsAllowed).Select(p => p.Role.Code).OrderBy(c => c).ToListAsync(Token);

    protected async Task SaveAsync(params object[] entities)
    {
        Context.AddRange(entities);
        await Context.SaveChangesAsync(Token);
        Context.ChangeTracker.Clear();
    }

    /// <summary>The database refuses the row and names the constraint. The transaction stays usable.</summary>
    protected async Task AssertRefusedAsync(string constraint, object entity)
    {
        Context.Add(entity);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => Context.SaveChangesAsync(Token));
        Assert.Contains(constraint, exception.InnerException!.Message, StringComparison.Ordinal);
        Context.ChangeTracker.Clear();
    }

    /// <summary>The same for a saved row that is changed.</summary>
    protected async Task AssertChangeRefusedAsync<T>(string constraint, int id, Action<T> change)
        where T : class
    {
        change((await Context.FindAsync<T>([id], Token))!);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => Context.SaveChangesAsync(Token));
        Assert.Contains(constraint, exception.InnerException!.Message, StringComparison.Ordinal);
        Context.ChangeTracker.Clear();
    }
}
