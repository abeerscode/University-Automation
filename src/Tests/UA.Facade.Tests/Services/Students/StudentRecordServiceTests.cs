using System.Text;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Students;

/// <summary>The scope checks run through the real <see cref="AccessService"/> with the permissions that STU1 seeds. Today is 10 January 2027.</summary>
public class StudentRecordServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private const string Migrated = "24101041";
    private const string Admitted = "27101001";
    private const string OfBba = "24102001";
    private static readonly string Stamp = Convert.ToBase64String([1]);

    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(50, new HeldRole(Roles.Registrar));
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly IDocumentService _documents = Substitute.For<IDocumentService>();
    private readonly IAuditLogWriter _auditLog = Substitute.For<IAuditLogWriter>();
    private readonly IExportFileWriter _writer = Substitute.For<IExportFileWriter>();
    private readonly IPersonalDataCipher _cipher = Substitute.For<IPersonalDataCipher>();
    private readonly IReferenceDataService _reference = Substitute.For<IReferenceDataService>();
    private readonly IConfigurationParameterService _parameters = Substitute.For<IConfigurationParameterService>();
    private readonly List<Student> _students = [];
    private readonly List<StudentStatusHistory> _statuses = [];
    private readonly List<StudentPlacement> _placements = [];
    private readonly List<StudentPriorExam> _exams = [];
    private readonly List<StudentPriorExamSubject> _subjects = [];
    private readonly List<StudentDocument> _files = [];
    private readonly List<StudentRecordChange> _changes = [];
    private readonly List<UserAccount> _accounts = [];
    private readonly List<Batch> _batches = [];
    private readonly List<Section> _sections = [];
    private readonly IRepository<Student> _repository;
    private readonly List<RolePermission> _matrix;
    private readonly List<AuditEntry> _entries = [];
    private readonly AuditContext _context = new();
    private StudentRecordService _service;

    public StudentRecordServiceTests()
    {
        _reference.GetDepartmentsAsync(Arg.Any<CancellationToken>()).Returns([new DepartmentDto(Cse, "CSE", "Computer Science"), new DepartmentDto(Bba, "BBA", "Business")]);
        _parameters.GetIntAsync(ParameterCodes.MaximumDurationYears, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<DateOnly?>(2) < new DateOnly(2027, 1, 1) ? 7 : 8); // a longer maximum from the batch of 2027 on
        _approvals.RequireAsync("REG-RECO-2027-0001", ApprovalTypeCodes.StudentRecordChange, Cse, null, Arg.Any<CancellationToken>()).Returns(77);
        _approvals.RequireAsync("WRONG", ApprovalTypeCodes.StudentRecordChange, Cse, null, Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "no"));
        _documents.SaveWithAsync(Arg.Any<FileUpload>(), Arg.Any<string>(), Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<UploadedDocument, Task>>()(new UploadedDocument { Id = 70 }));
        _documents.OpenAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new FileDownload("f", "x", [1]));
        _writer.Supports(Arg.Any<ExportFormat>()).Returns(true);
        _writer.Write(Arg.Any<ExportTable>(), Arg.Any<ExportFormat>()).Returns(new FileDownload("students.xlsx", "x", [1]));
        _cipher.Encrypt(Arg.Any<string>(), Arg.Any<string>()).Returns(call => Encoding.UTF8.GetBytes(call.ArgAt<string>(1) + "|" + call.ArgAt<string>(0)));
        _cipher.Decrypt(Arg.Any<byte[]>(), Arg.Any<string>()).Returns(call => Encoding.UTF8.GetString(call.ArgAt<byte[]>(0))[(call.ArgAt<string>(1).Length + 1)..]);
        _matrix =
        [
            .. new[] { Permissions.StudentView, Permissions.StudentPersonalDataView, Permissions.StudentExport, Permissions.StudentEdit, Permissions.StudentIdentityNumberView }
                .Select(p => Grant(Roles.Registrar, RoleScopeType.University, p)),
            .. new[] { Permissions.StudentView, Permissions.StudentPersonalDataView, Permissions.StudentExport }.Select(p => Grant(Roles.DepartmentChairman, RoleScopeType.Department, p)),
            Grant(Roles.Accountant, RoleScopeType.University, Permissions.StudentView),
            Grant(Roles.SystemAdministrator, RoleScopeType.University, Permissions.StudentIdentityNumberView) // never in the matrix: even then refused
        ];
        AddStudent(Migrated, Cse, 2024, isMigrated: true);
        AddStudent(Admitted, Cse, 2027, isMigrated: false);
        AddStudent(OfBba, Bba, 2024, isMigrated: true);
        _repository = _students.AsRepository();
        _service = NewRequest();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private StudentRecordService NewRequest()
    {
        var access = new AccessService(_matrix.AsRepository(), _user, new AuditContext());
        return new StudentRecordService(_repository, _statuses.AsRepository(), _placements.AsRepository(), _exams.AsRepository(), _subjects.AsRepository(),
            _files.AsRepository(), _changes.AsRepository(), _accounts.AsRepository(), _batches.AsRepository(), _sections.AsRepository(), _reference, _parameters,
            new StudentRecordApproval(_changes.AsRepository(), _approvals, _context), _documents, _cipher, _auditLog, _entries.AsRepository(), new Exporter(access, _writer, _auditLog, _unitOfWork, _clock), access, _clock, _unitOfWork);
    }

    [Theory]
    [InlineData(null, false, "24101041 24102001 27101001")]
    [InlineData("nothing", true, "24101041 24102001 27101001")] // a column that the list does not know
    [InlineData(StudentSort.Id, true, "27101001 24102001 24101041")]
    [InlineData(StudentSort.Name, false, "27101001 24102001 24101041")]
    [InlineData(StudentSort.Batch, true, "27101001 24101041 24102001")]
    [InlineData(StudentSort.Status, true, "24102001 24101041 27101001")]
    public async Task UI40_The_list_is_sorted_by_the_chosen_column(string? column, bool isDescending, string expected)
    {
        foreach (var (student, name) in _students.Zip(["Zahid", "Anika", "Karim"]))
            student.NameEnglish = name;
        _students.Single(s => s.StudentId == OfBba).Status = StudentStatus.Suspended;

        var list = await _service.SearchAsync(new StudentSearchRequest(Sort: new SortOrder(column, isDescending)), Token);

        Assert.Equal(expected.Split(' '), list.Items.Select(s => s.StudentId));
    }

    [Fact]
    public async Task FRSTU17_The_list_is_filtered_and_shows_the_semester_or_the_expected_return()
    {
        var student = _students[0];
        student.Status = StudentStatus.AwaitingReadmission;
        _statuses.Add(new StudentStatusHistory { Id = 1, StudentId = Migrated, NewStatus = StudentStatus.AwaitingReadmission, ReturnYear = 2027, ReturnSemester = 2 });

        var all = (await _service.SearchAsync(new StudentSearchRequest(), Token)).Items;
        Assert.Equal([Migrated, OfBba, Admitted], all.Select(s => s.StudentId).OrderBy(id => id == Admitted));
        Assert.Equal((null, "2027, semester 2", 2024, "A"), all.Where(s => s.StudentId == Migrated).Select(s => (s.YearSemester, s.ExpectedReturn, s.Batch, s.Section)).Single());
        Assert.Equal(("4-1", null, true), all.Where(s => s.StudentId == OfBba).Select(s => (s.YearSemester, s.ExpectedReturn, s.MayEdit)).Single());

        Assert.Equal([Migrated], await FindAsync(new StudentSearchRequest(Text: " 24101 ")));
        Assert.Equal([Admitted], await FindAsync(new StudentSearchRequest(Text: "নাম 27101001")));
        Assert.Equal([OfBba], await FindAsync(new StudentSearchRequest(DepartmentId: Bba)));
        Assert.Equal([Admitted], await FindAsync(new StudentSearchRequest(Batch: 2027)));
        Assert.Empty(await FindAsync(new StudentSearchRequest(Section: "B")));
        Assert.Equal([Migrated], await FindAsync(new StudentSearchRequest(Status: "AwaitingReadmission")));
        Assert.Equal([OfBba], await FindAsync(new StudentSearchRequest(YearSemester: "4-1"))); // the other of that batch is not enrolled
        Assert.Empty(await FindAsync(new StudentSearchRequest(YearSemester: "2-2")));
    }

    [Fact]
    public async Task SR04_A_department_role_sees_only_the_students_of_its_department()
    {
        BeChairman(Cse);

        Assert.Equal([Migrated, Admitted], await FindAsync(new StudentSearchRequest()));
        Assert.Empty(await FindAsync(new StudentSearchRequest(DepartmentId: Bba)));
        Assert.False((await _service.GetAsync(Migrated, Token)).Rights.MayEdit);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(OfBba, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenPictureAsync(OfBba, StudentPicture.Photo, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenDocumentAsync(OfBba, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.UpdatePersonAsync(Person(Migrated), Token));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync("24101999", Token));
    }

    [Fact]
    public async Task FRSTU03_FRSTU06_Each_office_gets_only_the_buttons_that_work_for_it()
    {
        _matrix.Add(Grant(Roles.Registrar, RoleScopeType.University, Permissions.StudentStatusChange));
        _matrix.Add(Grant(Roles.DepartmentCoordinator, RoleScopeType.Department, Permissions.StudentView));
        _matrix.Add(Grant(Roles.DepartmentCoordinator, RoleScopeType.Department, Permissions.StudentSectionChange));
        var joined = new DateOnly(2024, 1, 8);
        _statuses.Add(new StudentStatusHistory { Id = 1, StudentId = Migrated, NewStatus = StudentStatus.Active, EffectiveDate = joined });
        _statuses.Add(new StudentStatusHistory { Id = 2, StudentId = Migrated, OldStatus = StudentStatus.Active, NewStatus = StudentStatus.Expelled, EffectiveDate = joined });
        _students[0].Status = StudentStatus.Expelled;

        Be(new HeldRole(Roles.Registrar));
        var rights = (await _service.GetAsync(Migrated, Token)).Rights;
        Assert.Equal((false, true, true, false, false), (rights.MayChangeStatus, rights.MayCorrectStatus, rights.MayTakeBackStatus, rights.MayChangeSection, rights.MayCorrectSection));
        Assert.Equal([(false, false), (true, false)], (await _service.SearchAsync(new StudentSearchRequest(DepartmentId: Cse), Token)).Items
            .OrderBy(s => s.StudentId).Select(s => (s.MayChangeStatus, s.MayChangeSection)));

        Be(new HeldRole(Roles.DepartmentCoordinator, Cse));
        rights = (await _service.GetAsync(Admitted, Token)).Rights;
        Assert.Equal((false, false, false, true, false), (rights.MayChangeStatus, rights.MayCorrectStatus, rights.MayTakeBackStatus, rights.MayChangeSection, rights.MayCorrectSection));
        Assert.Equal([(false, false), (false, true)], (await _service.SearchAsync(new StudentSearchRequest(), Token)).Items
            .OrderBy(s => s.StudentId).Select(s => (s.MayChangeStatus, s.MayChangeSection)));
    }

    [Fact]
    public async Task NFRPRV01_Who_may_see_the_list_only_gets_no_personal_data()
    {
        Be(new HeldRole(Roles.Accountant));

        var student = await _service.GetAsync(Migrated, Token);

        Assert.Null(student.Personal);
        Assert.Equal((Migrated, "4-1", new DateOnly(2030, 12, 31)), (student.StudentId, student.YearSemester, student.StudyLimit)); // BR-02
        Assert.Equal(new DateOnly(2034, 12, 31), (await _service.GetAsync(Admitted, Token)).StudyLimit); // the new maximum counts only for the new batch
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenPictureAsync(Migrated, StudentPicture.Signature, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(new StudentSearchRequest(OnlyWithGaps: true), Token));
        Assert.Equal((false, false), await _service.GetChoicesAsync(Token) is var choices ? (choices.MayFindGaps, choices.MayExport) : default);
    }

    [Fact]
    public async Task FRSTU05_The_history_shows_every_status_and_section_with_the_correction_of_a_wrong_row()
    {
        var approval = new ApprovalRecord { ReferenceNo = "REG-STAT-2026-0001" };
        _statuses.Add(new StudentStatusHistory { Id = 1, StudentId = Migrated, NewStatus = StudentStatus.Active, EffectiveDate = new DateOnly(2024, 1, 8), CreatedBy = 60 });
        _statuses.Add(new StudentStatusHistory { Id = 2, StudentId = Migrated, OldStatus = StudentStatus.Active, NewStatus = StudentStatus.Suspended, EffectiveDate = new DateOnly(2026, 7, 1), ApprovalRecord = approval, Reason = "Decision" });
        _statuses.Add(new StudentStatusHistory { Id = 3, StudentId = Migrated, OldStatus = StudentStatus.Active, NewStatus = StudentStatus.Suspended, EffectiveDate = new DateOnly(2026, 7, 2), ApprovalRecord = approval, Reason = "Wrong day", CorrectsId = 2 });
        _placements.Add(new StudentPlacement { Id = 1, StudentId = Migrated, Section = _students[0].Section, StartDate = new DateOnly(2024, 1, 8) });
        _accounts.Add(new UserAccount { Id = 60, DisplayName = "Clerk" });

        var history = (await _service.GetAsync(Migrated, Token)).History;

        Assert.Equal([("Suspended", false), ("Suspended", true), ("Active", false), ("Batch 2024, section A", false)],
            history.OrderByDescending(h => h.From).ThenBy(h => h.New).Select(h => (h.New, h.IsCorrected)));
        Assert.Equal("Clerk", history.Single(h => h.New == "Active").EnteredBy);

        Be(new HeldRole(Roles.Accountant));
        Assert.All((await _service.GetAsync(Migrated, Token)).History, h => Assert.Null(h.Reason));
    }

    [Fact]
    public async Task NFRPRV02_The_number_is_encrypted_for_its_student_and_each_view_is_logged_before_it_is_shown()
    {
        await _service.SetIdentityNumberAsync(new SetIdentityNumberRequest(Gap(Migrated), "NationalId", " 1234 567 890 "), Token);

        Assert.Equal((IdentityNumberType.NationalId, "stu.Student:24101041|1234567890"),
            (_students[0].IdentityNumberType!.Value, Encoding.UTF8.GetString(_students[0].IdentityNumberCiphertext!)));
        Assert.Equal("NationalId", (await _service.GetAsync(Migrated, Token)).Personal!.IdentityNumberType);
        _unitOfWork.ClearReceivedCalls();

        Assert.Equal("1234567890", await _service.ShowIdentityNumberAsync(Migrated, Token));

        Received.InOrder(() =>
        {
            _auditLog.AddAsync(AuditAction.Viewed, ModuleCodes.Students, "stu.Student", Migrated, Arg.Is<string>(s => !s.Contains("1234567890")), Token);
            _unitOfWork.SaveChangesAsync(Token);
            _cipher.Decrypt(Arg.Any<byte[]>(), "stu.Student:24101041");
        });
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ShowIdentityNumberAsync(OfBba, Token));
    }

    [Theory]
    [InlineData(Roles.SystemAdministrator, null)]
    [InlineData(Roles.DepartmentChairman, Cse)]
    public async Task NFRPRV02_Nobody_but_the_Registrar_sees_the_number_whatever_the_matrix_says(string role, int? departmentId)
    {
        _students[0].IdentityNumberCiphertext = [1];
        Be(new HeldRole(role, departmentId));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ShowIdentityNumberAsync(Migrated, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SetIdentityNumberAsync(new SetIdentityNumberRequest(Gap(Migrated), "NationalId", "1234567890"), Token));
        _cipher.DidNotReceiveWithAnyArgs().Decrypt(default!, default!);
    }

    [Fact]
    public async Task SR04_Only_who_may_edit_and_see_the_personal_data_gets_the_right_to_edit()
    {
        _matrix.Add(Grant(Roles.Accountant, RoleScopeType.University, Permissions.StudentEdit));
        Be(new HeldRole(Roles.Accountant));

        Assert.False((await _service.GetAsync(Migrated, Token)).Rights.MayEdit);
        Assert.All((await _service.SearchAsync(new StudentSearchRequest(), Token)).Items, s => Assert.False(s.MayEdit));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.UpdatePersonAsync(Person(Migrated), Token));

        _matrix.Add(Grant(Roles.Accountant, RoleScopeType.University, Permissions.StudentPersonalDataView));
        Be(new HeldRole(Roles.Accountant));
        Assert.Equal(new StudentRightsDto(true, false, false), (await _service.GetAsync(Migrated, Token)).Rights);
        Be(new HeldRole(Roles.Registrar));
        Assert.Equal(new StudentRightsDto(true, false, true), (await _service.GetAsync(Migrated, Token)).Rights);
    }

    [Fact]
    public async Task FRSTU16_Gaps_of_a_migrated_student_are_filled_without_an_approval_and_each_step_is_saved_once()
    {
        await _service.UpdatePersonAsync(Person(Migrated) with { BloodGroup = "O-" }, Token);
        await _service.UpdateAddressesAsync(new UpdateAddressesRequest(Gap(Migrated), " Mirpur, Dhaka ", null), Token);
        await _service.UpdateContactsAsync(new UpdateContactsRequest(Gap(Migrated),
            new ContactPersonDto("Kamal", "Father", "01712345678"), new ContactPersonDto("Salma", "Mother", "01812345678")), Token);

        var student = _students[0];
        Assert.Equal(("Mirpur, Dhaka", "O-", "Kamal", "Salma"), (student.PresentAddress, student.BloodGroup, student.GuardianName, student.EmergencyContactName));
        Assert.Empty(_changes);
        _repository.Received(3).Update(student); // SR-12: the RowVersion of the record moves with every step
        await _unitOfWork.Received(3).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BR41_A_correction_needs_the_approval_and_keeps_it_with_the_change()
    {
        var request = Person(Migrated) with { NameEnglish = " Tahsin Ahmed " };
        await RefusedAsync("FR-STU-16", () => _service.UpdatePersonAsync(request, Token));
        await RefusedAsync("BR-41", () => _service.UpdatePersonAsync(request with { Change = Approved(Migrated) with { ApprovalReferenceNo = "WRONG" } }, Token));
        await RefusedAsync("FR-STU-16", () => _service.UpdatePersonAsync(request with { Change = Approved(Migrated) with { Reason = " " } }, Token));
        Assert.Equal("Name 24101041", _students[0].NameEnglish);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

        await _service.UpdatePersonAsync(request with { Change = Approved(Migrated) }, Token);

        Assert.Equal(("Tahsin Ahmed", "Tahsin Ahmed"), (_students[0].NameEnglish, _accounts[0].DisplayName)); // SEC1, open point 3
        Assert.Equal("On the approval REG-RECO-2027-0001", _context.Summary);
        Assert.Equal((Migrated, 77, "Board corrected it"), _changes.Select(c => (c.StudentId, c.ApprovalRecordId, c.Reason)).Single());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UI60_An_approved_change_shows_the_old_and_new_values_of_its_own_save_only()
    {
        var time = new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));
        const string summary = "On the approval REG-RECO-2027-0001";
        _changes.Add(new StudentRecordChange { Id = 5, StudentId = Migrated, Reason = "R", ApprovalRecord = new ApprovalRecord { ReferenceNo = "REG-RECO-2027-0001" } });
        _entries.Add(Entry(1, "stu.Student", Migrated, time, null, ("BloodGroup", null, "A+"))); // a gap, without an approval
        _entries.Add(Entry(2, "stu.Student", Migrated, time, summary, ("MotherName", "Rahima Khaton", "Rahima Khatun"), ("PhotoDocumentId", "3", "4")));
        _entries.Add(Entry(3, "stu.StudentRecordChange", "5", time.AddSeconds(1), summary, ("Reason", null, "R")));
        _entries.Add(Entry(4, "stu.Student", Migrated, time.AddMinutes(1), summary, ("FatherName", "A", "B"))); // another change on the same approval
        _entries.Add(Entry(5, "stu.Student", OfBba, time, summary, ("FatherName", "C", "D")));
        _entries.Add(Entry(6, "sec.UserAccount", "1", time, summary, ("Email", "a@example.test", "b@example.test"), ("DisplayName", "Old", "New"))); // the name is on the student

        var values = (await _service.GetAsync(Migrated, Token)).Personal!.Changes.Single().Values;

        Assert.Equal([new ChangedValueDto(null, "MotherName", "Rahima Khaton", "Rahima Khatun"), new ChangedValueDto(null, "Photo", "A file", "Another file"),
            new ChangedValueDto(null, "Email", "a@example.test", "b@example.test")], values);

        static AuditEntry Entry(int id, string table, string key, DateTimeOffset at, string? summary, params (string Field, string? Old, string? New)[] fields)
        {
            var entry = new AuditEntry { Id = id, EntityName = table, EntityKey = key, OccurredAt = at, Summary = summary, UserAccountId = 1, Action = AuditAction.Updated };
            foreach (var (field, old, @new) in fields)
                entry.Changes.Add(new AuditEntryChange { FieldName = field, OldValue = old, NewValue = @new });
            return entry;
        }
    }

    [Fact]
    public async Task FRSTU16_The_admission_from_the_old_records_is_corrected_with_an_approval()
    {
        _parameters.GetIntAsync(ParameterCodes.ReadmissionsAllowed, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(2);
        foreach (var student in _students)
            student.AdmissionBatchId = student.AdmissionBatch.Id;
        _placements.Add(new StudentPlacement { Id = 1, StudentId = Migrated, Section = _students[0].Section, StartDate = new DateOnly(2024, 1, 8), Cause = PlacementCause.Migration });
        var right = new CorrectAdmissionRequest(Approved(Migrated), new DateOnly(2024, 1, 15), 1);

        await RefusedAsync("FR-STU-16", () => _service.CorrectAdmissionAsync(right with { Change = Gap(Migrated) }, Token));
        await RefusedAsync("FR-STU-16", () => _service.CorrectAdmissionAsync(right with { EarlierReadmissions = 3 }, Token));
        await RefusedAsync("FR-STU-16", () => _service.CorrectAdmissionAsync(right with { AdmissionDate = new DateOnly(2005, 3, 14) }, Token));
        await RefusedAsync("FR-STU-16", () => _service.CorrectAdmissionAsync(right with { Change = Approved(Admitted) }, Token)); // admitted in the system
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());

        await _service.CorrectAdmissionAsync(right, Token);

        Assert.Equal((new DateOnly(2024, 1, 15), (byte)1), (_students[0].AdmissionDate, _students[0].EarlierReadmissions));
        Assert.Equal((Migrated, 77), _changes.Select(c => (c.StudentId, c.ApprovalRecordId)).Single());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        BeChairman(Cse);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CorrectAdmissionAsync(right, Token));
    }

    [Fact]
    public async Task FRSTU16_A_student_admitted_in_the_system_gets_only_the_first_emergency_contact_without_an_approval()
    {
        var contact = new ContactPersonDto("Salma", "Mother", "01812345678");

        await RefusedAsync("FR-STU-16", () => _service.UpdatePersonAsync(Person(Admitted) with { BloodGroup = "A+" }, Token));
        await _service.UpdateContactsAsync(new UpdateContactsRequest(Gap(Admitted), None, contact), Token);
        await RefusedAsync("FR-STU-16", () => _service.UpdateContactsAsync(new UpdateContactsRequest(Gap(Admitted), None, contact with { Name = "Rina" }), Token));
        await RefusedAsync("FR-STU-16", () => _service.AddDocumentAsync(Gap(Admitted), "HSC certificate", File, Token));
        Assert.Empty(_changes);
    }

    [Fact]
    public async Task FRSTU01_Wrong_values_are_refused_with_the_fix()
    {
        var update = Person(Migrated);
        await RefusedAsync("FR-STU-01", () => _service.UpdatePersonAsync(update with { NameEnglish = " " }, Token));
        await RefusedAsync("FR-STU-01", () => _service.UpdatePersonAsync(update with { Gender = "9" }, Token));
        await RefusedAsync("FR-STU-01", () => _service.UpdatePersonAsync(update with { BloodGroup = "C+" }, Token));
        await RefusedAsync("FR-STU-01", () => _service.UpdatePersonAsync(update with { DateOfBirth = new DateOnly(2024, 1, 8) }, Token));
        await RefusedAsync("FR-STU-01", () => _service.UpdateContactsAsync(new UpdateContactsRequest(Gap(Migrated), None, new ContactPersonDto("Salma", null, null)), Token));
        await RefusedAsync("FR-STU-01", () => _service.UpdateContactsAsync(new UpdateContactsRequest(Gap(Migrated), new ContactPersonDto("Kamal", "Father", "none"), None), Token));
        await RefusedAsync("FR-STU-16", () => _service.UpdatePersonAsync(update with { NameBangla = null }, Token)); // never emptied again
        await RefusedAsync("FR-STU-01", () => _service.SetIdentityNumberAsync(new SetIdentityNumberRequest(Gap(Migrated), "NationalId", "12"), Token));
        await RefusedAsync("FR-STU-01", () => _service.SetIdentityNumberAsync(new SetIdentityNumberRequest(Gap(Migrated), "Passport", "1234567890"), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR12_A_record_that_somebody_else_changed_is_not_overwritten() =>
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.UpdatePersonAsync(Person(Migrated) with { Change = Gap(Migrated) with { RowVersion = "old" } }, Token));

    [Fact]
    public async Task BR27_A_result_is_added_and_a_later_change_switches_the_old_lines_off()
    {
        var hsc = new PriorExamDto("HSC", "HSC", "Dhaka", "1", "2", 2023, "Science", 4.83m, "Physics: A+\nBangla: A");
        await _service.SavePriorExamAsync(new SavePriorExamRequest(Gap(Migrated), hsc), Token);
        var exam = Assert.Single(_exams);
        Assert.Equal((Migrated, ExamLevel.HSC, (short)2023, 4.83m), (exam.StudentId, exam.ExamLevel, exam.PassingYear, exam.Gpa));
        Assert.Equal(["Physics", "Bangla"], _subjects.Select(s => s.SubjectName));
        foreach (var line in _subjects)
            exam.Subjects.Add(line);

        await _service.SavePriorExamAsync(new SavePriorExamRequest(Gap(Migrated), hsc), Token); // the same again changes nothing
        await RefusedAsync("FR-STU-16", () => _service.SavePriorExamAsync(new SavePriorExamRequest(Gap(Migrated), hsc with { Gpa = 5m }), Token));
        await _service.SavePriorExamAsync(new SavePriorExamRequest(Approved(Migrated), hsc with { Subjects = "PHYSICS: A\nChemistry: A+" }), Token);

        Assert.Equal([("PHYSICS", "A", true), ("Bangla", "A", false), ("Chemistry", "A+", true)], _subjects.Select(s => (s.SubjectName, s.LetterGrade, s.IsActive)));
        Assert.Single(_changes);
        await RefusedAsync("BR-27", () => _service.SavePriorExamAsync(new SavePriorExamRequest(Gap(Migrated), hsc with { Level = "SSC" }), Token));
        await RefusedAsync("BR-27", () => _service.SavePriorExamAsync(new SavePriorExamRequest(Gap(Migrated), hsc with { Subjects = "" }), Token));
    }

    [Fact]
    public async Task FRSTU01_Photo_signature_and_documents_are_kept_with_their_category()
    {
        await _service.SavePictureAsync(Gap(Migrated), StudentPicture.Photo, File, Token);
        await _service.SavePictureAsync(Gap(Migrated), StudentPicture.Signature, File, Token);
        await _service.AddDocumentAsync(Gap(Migrated), " HSC certificate ", File, Token);

        Assert.Equal((70, 70), (_students[0].PhotoDocument!.Id, _students[0].SignatureDocument!.Id));
        Assert.Equal(("HSC certificate", Migrated), _files.Select(f => (f.Title, f.StudentId)).Single());
        Received.InOrder(() =>
        {
            _documents.SaveWithAsync(File, DocumentCategoryCodes.Photo, Arg.Any<Func<UploadedDocument, Task>>(), Token);
            _documents.SaveWithAsync(File, DocumentCategoryCodes.Signature, Arg.Any<Func<UploadedDocument, Task>>(), Token);
            _documents.SaveWithAsync(File, DocumentCategoryCodes.CertificateScan, Arg.Any<Func<UploadedDocument, Task>>(), Token);
        });
    }

    [Fact]
    public async Task BR42_A_document_added_by_mistake_is_hidden_with_an_approval_and_belongs_to_its_student()
    {
        _files.Add(new StudentDocument { Id = 5, StudentId = Migrated, Title = "HSC certificate", UploadedDocumentId = 70 });
        await _service.OpenDocumentAsync(Migrated, 5, Token);
        await _documents.Received(1).OpenAsync(70, "HSC certificate of Name 24101041 (24101041)", Token);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.OpenDocumentAsync(OfBba, 5, Token)); // not through the page of another student

        await RefusedAsync("FR-STU-16", () => _service.HideDocumentAsync(Gap(Migrated), 5, Token));
        await _service.HideDocumentAsync(Approved(Migrated), 5, Token);

        Assert.False(_files[0].IsActive);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.OpenDocumentAsync(Migrated, 5, Token));
    }

    [Fact]
    public async Task FRSEC12_The_export_holds_the_own_department_and_is_logged()
    {
        BeChairman(Cse);
        ExportTable? written = null;
        _writer.Write(Arg.Do<ExportTable>(t => written = t), ExportFormat.Excel).Returns(new FileDownload("students.xlsx", "x", [1]));

        await _service.ExportAsync(new StudentSearchRequest(Status: "Active"), ExportFormat.Excel, Token);

        Assert.Equal([Migrated, Admitted], written!.Rows.Select(r => r[0]));
        await _auditLog.Received(1).AddAsync(AuditAction.Exported, ModuleCodes.Students, ReportCodes.Students, Arg.Is<string?>(k => k == null),
            Arg.Is<string>(s => s.Contains("Department CSE, status Active")), Token);

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ExportAsync(new StudentSearchRequest(DepartmentId: Bba), ExportFormat.Excel, Token));
        Be(new HeldRole(Roles.Accountant));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ExportAsync(new StudentSearchRequest(), ExportFormat.Excel, Token));
    }

    [Fact]
    public async Task FRSTU17_The_filters_offer_the_batches_and_sections_of_the_own_department()
    {
        BeChairman(Bba);

        var choices = await _service.GetChoicesAsync(Token);

        Assert.Equal((Bba, 2024, "A", true, true), (choices.Departments.Single().Id, choices.Batches.Single(), choices.Sections.Single(), choices.MayFindGaps, choices.MayExport));
    }

    private static readonly FileUpload File = new("scan.pdf", [1]);

    private static RecordChangeRequest Gap(string id) => new(id, Stamp, null, null);

    private static RecordChangeRequest Approved(string id) => new(id, Stamp, " REG-RECO-2027-0001 ", " Board corrected it ");

    /// <summary>The person as the record has it.</summary>
    private UpdatePersonRequest Person(string id)
    {
        var s = _students.Single(s => s.StudentId == id);
        return new UpdatePersonRequest(Gap(id), s.NameEnglish, s.NameBangla, s.FatherName, s.MotherName, s.DateOfBirth, s.Gender.ToString(), s.Nationality, s.BloodGroup);
    }

    private static readonly ContactPersonDto None = new(null, null, null);

    private async Task<IEnumerable<string>> FindAsync(StudentSearchRequest request) => (await _service.SearchAsync(request, Token)).Items.Select(s => s.StudentId);

    private void BeChairman(int departmentId) => Be(new HeldRole(Roles.DepartmentChairman, departmentId));

    private void Be(HeldRole role)
    {
        _user.HeldRoles = [role];
        _service = NewRequest();
    }

    private static async Task RefusedAsync(string ruleId, Func<Task> action) => Assert.Equal(ruleId, (await Assert.ThrowsAsync<BusinessRuleException>(action)).RuleId);

    private void AddStudent(string id, int departmentId, short batchYear, bool isMigrated)
    {
        var code = departmentId == Cse ? "BSC-CSE" : "BBA";
        var batch = new Batch
        {
            Id = _batches.Count + 1, AdmissionYear = batchYear,
            Program = new Program { Id = departmentId, Code = code, DepartmentId = departmentId, Department = new Department { Id = departmentId, Name = code } }
        };
        var section = new Section { Id = _sections.Count + 1, Batch = batch, Name = "A" };
        var account = new UserAccount { Id = _accounts.Count + 1, UserName = id, DisplayName = $"Name {id}" };
        _batches.Add(batch);
        _sections.Add(section);
        _accounts.Add(account);
        _students.Add(new Student
        {
            StudentId = id, UserAccountId = account.Id, UserAccount = account, AdmissionBatch = batch, Section = section, SectionId = section.Id, EarlierReadmissions = 0,
            NameEnglish = $"Name {id}", NameBangla = $"নাম {id}", FatherName = "Kamal", MotherName = "Salma", DateOfBirth = new DateOnly(2005, 3, 14), Gender = Gender.Male,
            AdmissionDate = new DateOnly(2024, 1, 8), ImportBatchId = isMigrated ? 1 : null, RowVersion = [1]
        });
    }

    private static RolePermission Grant(string role, RoleScopeType scope, string permission) => new()
    {
        Role = new Role { Code = role, ScopeType = scope }, Permission = new Permission { Code = permission }, IsAllowed = true
    };
}
