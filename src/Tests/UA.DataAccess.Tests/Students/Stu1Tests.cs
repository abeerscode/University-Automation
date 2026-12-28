using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Data.Interceptors;
using UA.DataAccess.Tests.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Students;

/// <summary>
/// The migrated database matches docs/database/schema/02-student-management.md (STU1). Every test works in a transaction
/// that is rolled back, so the tests leave no rows behind.
/// </summary>
[Collection("Audit log")]
public sealed class Stu1Tests(SqlServerFixture fixture) : IAsyncLifetime
{
    private const int CseProgram = 1;
    private const string Id = "27101001";

    private readonly FixedClock _clock = new();
    private readonly FakeUser _currentUser = new();
    private UniversityAutomationDbContext _context = null!;
    private Section _section = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string> Tables =>
    [
        "stu.Student", "stu.StudentStatusHistory", "stu.StudentPlacement", "stu.StudentPriorExam", "stu.StudentPriorExamSubject",
        "stu.StudentDocument", "stu.StudentRecordChange"
    ];

    public async ValueTask InitializeAsync()
    {
        _context = fixture.CreateContext(_clock, _currentUser);
        await _context.Database.BeginTransactionAsync(Token);

        var batch = new Batch
        {
            ProgramId = CseProgram, AdmissionYear = 2027, Seats = 120,
            CurriculumVersion = new CurriculumVersion { ProgramId = CseProgram, VersionNo = 901, EffectiveFromYear = 2027 }
        };
        _section = new Section { Batch = batch, Name = "A", Capacity = 40, RollFrom = 1, RollTo = 40 };
        await SaveAsync(_section);
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task Table_exists_with_its_primary_key(string table) =>
        Assert.Equal(1, await _context.Database.SqlQuery<int>(
            $"SELECT COUNT(*) AS Value FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID({table})").SingleAsync(Token));

    [Fact]
    public async Task Seed_gives_the_student_permissions_to_the_approved_roles()
    {
        Assert.Equal(
            [Roles.Accountant, Roles.ControllerOfExaminations, Roles.DepartmentChairman, Roles.DepartmentCoordinator, Roles.ExamOfficeStaff, Roles.Registrar],
            await AllowedRolesAsync(Permissions.StudentView));
        Assert.Equal([Roles.DepartmentChairman, Roles.DepartmentCoordinator, Roles.Registrar], await AllowedRolesAsync(Permissions.StudentPersonalDataView));
        Assert.Equal([Roles.DepartmentChairman, Roles.Registrar], await AllowedRolesAsync(Permissions.StudentExport));
        Assert.Equal([Roles.Registrar], await AllowedRolesAsync(Permissions.StudentEdit));
        Assert.Equal([Roles.ControllerOfExaminations, Roles.Registrar], await AllowedRolesAsync(Permissions.StudentStatusChange));
        Assert.Equal([Roles.DepartmentCoordinator], await AllowedRolesAsync(Permissions.StudentSectionChange));
        Assert.Equal([Permissions.StudentExport],
            await _context.Permissions.Where(p => p.IsExport && p.Code.StartsWith("STU.")).Select(p => p.Code).ToListAsync(Token));
    }

    [Fact]
    public async Task NFRPRV02_Only_the_Registrar_may_see_the_identity_number() =>
        Assert.Equal([Roles.Registrar], await AllowedRolesAsync(Permissions.StudentIdentityNumberView));

    [Fact]
    public async Task FRSTU01_Student_with_history_exams_and_documents_round_trips()
    {
        var student = await NewStudentAsync(Id);
        student.StatusHistory.Add(new StudentStatusHistory { NewStatus = StudentStatus.Active, EffectiveDate = _clock.Today });
        student.Placements.Add(new StudentPlacement { SectionId = _section.Id, Cause = PlacementCause.Admission, StartDate = _clock.Today });
        var exam = NewExam(ExamLevel.HSC, ExamName.HSC);
        exam.Subjects.Add(new StudentPriorExamSubject { SubjectName = "Physics", LetterGrade = "A+" });
        student.PriorExams.Add(exam);
        student.Documents.Add(new StudentDocument { UploadedDocument = await NewDocumentAsync("CertificateScan"), Title = "HSC certificate" });
        student.RecordChanges.Add(new StudentRecordChange { ApprovalRecordId = await NewApprovalAsync("RECO", 1), Reason = "Name corrected" });
        await SaveAsync(student);

        var saved = await _context.Students.AsNoTracking().AsSplitQuery().Include(s => s.StatusHistory).Include(s => s.Placements)
            .Include(s => s.PriorExams).ThenInclude(e => e.Subjects).Include(s => s.Documents).Include(s => s.RecordChanges)
            .SingleAsync(s => s.StudentId == Id, Token);
        Assert.Equal("রহিম উদ্দিন", saved.NameBangla);
        Assert.Equal("Bangladeshi", saved.Nationality);
        Assert.Equal(_clock.Now, saved.CreatedAt);
        Assert.Equal(student.IdentityNumberCiphertext, saved.IdentityNumberCiphertext);
        Assert.Null(Assert.Single(saved.StatusHistory).OldStatus);
        Assert.Equal(_section.Id, Assert.Single(saved.Placements).SectionId);
        var savedExam = Assert.Single(saved.PriorExams);
        Assert.Equal(4.83m, savedExam.Gpa);
        Assert.True(Assert.Single(savedExam.Subjects).IsActive);
        Assert.True(Assert.Single(saved.Documents).IsActive);
        Assert.Single(saved.RecordChanges);
    }

    [Theory]
    [InlineData("2710100")]
    [InlineData("27101000")]
    [InlineData("2710100A")]
    public async Task BR04_The_student_id_has_eight_digits_and_a_roll(string id) =>
        await AssertRefusedAsync("CK_Student_StudentId", await NewStudentAsync(id));

    [Fact]
    public async Task BR04_A_student_id_and_an_account_belong_to_one_student()
    {
        var student = await NewStudentAsync(Id);
        await SaveAsync(student);

        await AssertRefusedAsync("PK_Student", await NewStudentAsync(Id));
        var other = await NewStudentAsync("27101002");
        other.UserAccount = null!;
        other.UserAccountId = student.UserAccountId;
        await AssertRefusedAsync("UX_Student_UserAccountId", other);
    }

    [Fact]
    public async Task FRSEC14_Only_a_migrated_student_may_have_gaps()
    {
        var student = await NewStudentAsync(Id);
        student.NameBangla = null;
        await AssertRefusedAsync("CK_Student_Complete", student);

        var migrated = NewMigratedStudent(Id);
        migrated.ImportBatch = new ImportBatch
        {
            ImportType = ImportType.Student, Status = ImportStatus.Validated, SourceDocument = await NewDocumentAsync("CertificateScan")
        };
        await SaveAsync(migrated);
        Assert.Null((await _context.Students.AsNoTracking().SingleAsync(s => s.StudentId == Id, Token)).PhotoDocumentId);
    }

    [Fact]
    public async Task FRSTU01_The_emergency_contact_and_the_identity_number_are_complete_or_absent()
    {
        var student = await NewStudentAsync(Id);
        student.EmergencyContactName = "Karim";
        await AssertRefusedAsync("CK_Student_EmergencyContact", student);

        student = await NewStudentAsync(Id);
        student.IdentityNumberCiphertext = null;
        await AssertRefusedAsync("CK_Student_IdentityNumber", student);
    }

    [Fact]
    public async Task BR44_A_status_change_needs_a_new_status_a_reason_and_an_approval()
    {
        await SaveAsync(await NewStudentAsync(Id));
        var approval = await NewApprovalAsync("RECO", 2);

        await AssertRefusedAsync("CK_StudentStatusHistory_Change", Change(StudentStatus.Active, StudentStatus.Active, approval));
        await AssertRefusedAsync("CK_StudentStatusHistory_Approval", Change(StudentStatus.Active, StudentStatus.Withdrawn, null));
        var withoutReason = Change(StudentStatus.Active, StudentStatus.Withdrawn, approval);
        withoutReason.Reason = null;
        await AssertRefusedAsync("CK_StudentStatusHistory_Reason", withoutReason);

        // The first row of a migrated student who is not Active needs an approval too (open point 8).
        await AssertRefusedAsync("CK_StudentStatusHistory_Approval",
            new StudentStatusHistory { StudentId = Id, NewStatus = StudentStatus.Withdrawn, EffectiveDate = _clock.Today });
    }

    [Fact]
    public async Task FRSTU04_A_suspension_has_an_end_and_a_return_semester()
    {
        await SaveAsync(await NewStudentAsync(Id));
        var approval = await NewApprovalAsync("RECO", 3);

        var withoutEnd = Suspension(approval);
        withoutEnd.SuspendedUntil = null;
        await AssertRefusedAsync("CK_StudentStatusHistory_SuspendedUntil", withoutEnd);
        var endsAtOnce = Suspension(approval);
        endsAtOnce.SuspendedUntil = endsAtOnce.EffectiveDate;
        await AssertRefusedAsync("CK_StudentStatusHistory_SuspendedUntil", endsAtOnce);
        var withoutReturn = Suspension(approval);
        withoutReturn.ReturnSemester = null;
        await AssertRefusedAsync("CK_StudentStatusHistory_Return", withoutReturn);
        var returnsWithoutNeed = Change(StudentStatus.Active, StudentStatus.Withdrawn, approval);
        (returnsWithoutNeed.ReturnYear, returnsWithoutNeed.ReturnSemester) = (2028, 1);
        await AssertRefusedAsync("CK_StudentStatusHistory_Return", returnsWithoutNeed);

        await SaveAsync(Suspension(approval));
    }

    [Fact]
    public async Task BR42_A_wrong_status_is_taken_back_once_and_never_deleted()
    {
        await SaveAsync(await NewStudentAsync(Id));
        var approval = await NewApprovalAsync("RECO", 4);
        await SaveAsync(new StudentStatusHistory { StudentId = Id, NewStatus = StudentStatus.Active, EffectiveDate = _clock.Today });
        await AssertRefusedAsync("UX_StudentStatusHistory_First",
            new StudentStatusHistory { StudentId = Id, NewStatus = StudentStatus.Active, EffectiveDate = _clock.Today });

        var wrong = Change(StudentStatus.Active, StudentStatus.Withdrawn, approval);
        await SaveAsync(wrong);
        var reversal = Change(StudentStatus.Withdrawn, StudentStatus.Active, approval);
        reversal.ReversesId = wrong.Id;
        await SaveAsync(reversal);

        var again = Change(StudentStatus.Withdrawn, StudentStatus.Active, approval);
        again.ReversesId = wrong.Id;
        await AssertRefusedAsync("UX_StudentStatusHistory_ReversesId", again);
        var both = Change(StudentStatus.Withdrawn, StudentStatus.Active, approval);
        (both.CorrectsId, both.ReversesId) = (reversal.Id, reversal.Id);
        await AssertRefusedAsync("CK_StudentStatusHistory_Link", both);

        _context.Remove(await _context.StudentStatusHistories.SingleAsync(h => h.Id == wrong.Id, Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task FRSTU06_A_section_change_needs_an_approval_and_the_first_placement_is_made_once()
    {
        await SaveAsync(await NewStudentAsync(Id));
        await SaveAsync(new StudentPlacement { StudentId = Id, SectionId = _section.Id, Cause = PlacementCause.Admission, StartDate = _clock.Today });

        await AssertRefusedAsync("UX_StudentPlacement_First",
            new StudentPlacement { StudentId = Id, SectionId = _section.Id, Cause = PlacementCause.Migration, StartDate = _clock.Today });
        await AssertRefusedAsync("CK_StudentPlacement_Approval",
            new StudentPlacement { StudentId = Id, SectionId = _section.Id, Cause = PlacementCause.SectionChange, StartDate = _clock.Today, Reason = "Asked" });
        await SaveAsync(new StudentPlacement
        {
            StudentId = Id, SectionId = _section.Id, Cause = PlacementCause.SectionChange, StartDate = _clock.Today, Reason = "Asked",
            ApprovalRecordId = await NewApprovalAsync("SECT", 5)
        });
    }

    [Fact]
    public async Task BR27_A_student_has_one_exam_of_each_level_and_its_name_fits_the_level()
    {
        var student = await NewStudentAsync(Id);
        student.PriorExams.Add(NewExam(ExamLevel.SSC, ExamName.OLevel));
        await SaveAsync(student);

        var second = NewExam(ExamLevel.SSC, ExamName.SSC);
        second.StudentId = Id;
        await AssertRefusedAsync("UX_StudentPriorExam_StudentId_ExamLevel", second);
        var wrongLevel = NewExam(ExamLevel.HSC, ExamName.Dakhil);
        wrongLevel.StudentId = Id;
        await AssertRefusedAsync("CK_StudentPriorExam_ExamName", wrongLevel);
    }

    [Fact]
    public async Task BR42_A_student_cannot_be_deleted()
    {
        await SaveAsync(await NewStudentAsync(Id));

        _context.Remove(await _context.Students.SingleAsync(s => s.StudentId == Id, Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task SR12_A_parallel_change_of_the_same_student_is_refused()
    {
        await SaveAsync(await NewStudentAsync(Id));
        var student = await _context.Students.SingleAsync(s => s.StudentId == Id, Token);
        await _context.Database.ExecuteSqlAsync($"UPDATE stu.Student SET PresentAddress = N'Khulna' WHERE StudentId = {Id}", Token);

        student.PresentAddress = "Rajshahi";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => _context.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task NFRPRV02_The_audit_log_says_that_the_identity_number_changed_but_never_its_value()
    {
        await SaveAsync(await NewStudentAsync(Id));
        var student = await _context.Students.SingleAsync(s => s.StudentId == Id, Token);
        student.IdentityNumberCiphertext = [.. Enumerable.Repeat((byte)9, 39)];
        student.PermanentAddress = "Sylhet";
        await _context.SaveChangesAsync(Token);

        Assert.Equal(_clock.Now, student.UpdatedAt);
        var entries = await _context.AuditEntries.AsNoTracking().Include(e => e.Changes)
            .Where(e => e.EntityName == "stu.Student" && e.EntityKey == Id).OrderBy(e => e.Id).ToListAsync(Token);
        Assert.Equal([AuditAction.Created, AuditAction.Updated], entries.Select(e => e.Action));
        Assert.All(entries, e => Assert.Equal(ModuleCodes.Students, e.ModuleCode));
        Assert.Equal(
            [
                (nameof(Student.IdentityNumberCiphertext), AuditInterceptor.HiddenValue, AuditInterceptor.HiddenValue),
                (nameof(Student.PermanentAddress), "Dhaka", "Sylhet")
            ],
            entries[1].Changes.Select(c => (c.FieldName, c.OldValue, c.NewValue)).OrderBy(c => c.FieldName, StringComparer.Ordinal));
        Assert.Equal(AuditInterceptor.HiddenValue, entries[0].Changes.Single(c => c.FieldName == nameof(Student.IdentityNumberCiphertext)).NewValue);
    }

    private Task<List<string>> AllowedRolesAsync(string permission) =>
        _context.RolePermissions.Where(p => p.Permission.Code == permission && p.IsAllowed).Select(p => p.Role.Code)
            .OrderBy(c => c).ToListAsync(Token);

    private static UserAccount NewAccount()
    {
        var name = Guid.NewGuid().ToString("N");
        return new UserAccount { UserName = name, DisplayName = name, Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid() };
    }

    private Student NewMigratedStudent(string id) => new()
    {
        StudentId = id, UserAccount = NewAccount(), AdmissionBatchId = _section.BatchId, SectionId = _section.Id,
        AdmissionDate = _clock.Today, EarlierReadmissions = 0, NameEnglish = "Rahim Uddin", FatherName = "Karim Uddin",
        MotherName = "Fatema Begum", DateOfBirth = new DateOnly(2008, 5, 1), Gender = Gender.Male
    };

    /// <summary>A student with everything that Section 11.2 calls mandatory.</summary>
    private async Task<Student> NewStudentAsync(string id)
    {
        var student = NewMigratedStudent(id);
        student.NameBangla = "রহিম উদ্দিন";
        student.BloodGroup = "AB+";
        student.IdentityNumberType = IdentityNumberType.NationalId;
        student.IdentityNumberCiphertext = [.. Enumerable.Repeat((byte)7, 39)];
        student.PresentAddress = "Dhaka";
        student.PermanentAddress = "Dhaka";
        student.GuardianName = "Karim Uddin";
        student.GuardianRelation = "Father";
        student.GuardianMobile = "01700000000";
        student.PhotoDocument = await NewDocumentAsync("Photo");
        student.SignatureDocument = await NewDocumentAsync("Signature");
        return student;
    }

    private async Task<UploadedDocument> NewDocumentAsync(string category) => new()
    {
        DocumentCategoryId = await _context.DocumentCategories.Where(c => c.Code == category).Select(c => c.Id).SingleAsync(Token),
        ContentType = "image/jpeg", FileName = "file.jpg", StorageKey = Guid.NewGuid().ToString("N"), SizeBytes = 1, Sha256 = new string('0', 64)
    };

    private async Task<int> NewApprovalAsync(string type, int serial)
    {
        var approval = new ApprovalRecord
        {
            ReferenceNo = $"REG-{type}-2027-{serial:0000}", DecisionDate = _clock.Today, Subject = "Test",
            ApprovalTypeId = await _context.ApprovalTypes.Where(t => t.Code == type).Select(t => t.Id).SingleAsync(Token),
            ApprovingBodyId = await _context.ApprovingBodies.Select(b => b.Id).FirstAsync(Token)
        };
        await SaveAsync(approval);
        return approval.Id;
    }

    private static StudentPriorExam NewExam(ExamLevel level, ExamName name) =>
        new() { ExamLevel = level, ExamName = name, Board = "Dhaka", RollNo = "123456", RegistrationNo = "1234567890", PassingYear = 2026, GroupName = "Science", Gpa = 4.83m };

    private StudentStatusHistory Change(StudentStatus from, StudentStatus to, int? approvalRecordId) => new()
    {
        StudentId = Id, OldStatus = from, NewStatus = to, EffectiveDate = _clock.Today, Reason = "Test", ApprovalRecordId = approvalRecordId
    };

    private StudentStatusHistory Suspension(int approvalRecordId)
    {
        var change = Change(StudentStatus.Active, StudentStatus.Suspended, approvalRecordId);
        change.SuspendedUntil = _clock.Today.AddMonths(6);
        (change.ReturnYear, change.ReturnSemester) = (2028, 1);
        return change;
    }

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
