using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Common;

public class ApprovalRecordServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IDocumentService _documents = Substitute.For<IDocumentService>();
    private readonly IReferenceDataService _reference = Substitute.For<IReferenceDataService>();
    private readonly ApprovalType _acting = new() { Id = 1, Code = "ACT", Name = "Acting appointment", IsActive = true };
    private readonly ApprovingBody _registrar = new() { Id = 1, Code = "REG", Name = "Registrar" };
    private readonly ApprovingBody _committee = new() { Id = 2, Code = "ACOM", Name = "Academic Committee", IsDepartmental = true };
    private readonly ApprovingBody _syndicate = new() { Id = 3, Code = "SYN", Name = "Syndicate" };
    private readonly ApprovalType _roleOrder = new() { Id = 3, Code = "ROLE", Name = "Role assignment", IsActive = true };
    private readonly Role _chairman = new()
    {
        Id = 5, Code = Roles.DepartmentChairman, Name = "Department Chairman", ScopeType = RoleScopeType.Department, CanBeActing = true,
        NeedsAuthorization = true
    };
    private readonly Role _registrarRole = new()
    {
        Id = 11, Code = Roles.Registrar, Name = "Registrar", ScopeType = RoleScopeType.Office, CanBeActing = true, NeedsAuthorization = true
    };
    private readonly Role _teacher = new() { Id = 4, Code = Roles.Teacher, Name = "Teacher", ScopeType = RoleScopeType.Department };
    private readonly UserAccount _rahim = new() { Id = 7, UserName = "rahim", DisplayName = "Rahim" };
    private readonly UserAccount _karim = new() { Id = 8, UserName = "karim", DisplayName = "Karim" };
    private readonly FakeUser _user = new(99);
    private readonly List<UserRole> _userRoles = [];
    private readonly List<ApprovalRecord> _records = [];
    private readonly List<ActingAppointment> _appointments = [];
    private readonly List<ConfigurationParameterValue> _parameterValues = [];
    private readonly ApprovalRecordService _service;

    private readonly List<CurriculumVersion> _curricula = [];
    private readonly List<CurriculumEquivalence> _equivalences = [];
    private readonly List<EmployeeStatusHistory> _employeeStatuses = [];
    private readonly List<AppointingAuthority> _authorities = [];
    private readonly List<AppointingAuthorityChange> _authorityChanges = [];
    private readonly List<StudentStatusHistory> _studentStatuses = [];
    private readonly List<StudentPlacement> _placements = [];
    private readonly List<StudentRecordChange> _studentChanges = [];
    private readonly List<MarkSchemeVersion> _markSchemes = [];

    public ApprovalRecordServiceTests()
    {
        // As in the first list: the Syndicate for both, the Registrar also for the Chairman (Q-19, Q-23).
        foreach (var kind in Enum.GetValues<AppointmentKind>())
        {
            InForce(kind, _registrarRole, _syndicate);
            InForce(kind, _chairman, _syndicate);
            InForce(kind, _chairman, _registrar);
        }

        UseScope(isUniversityWide: true);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Task>>()());
        _service = new ApprovalRecordService(_records.AsRepository(),
            new List<ApprovalType> { _acting, new() { Id = 2, Code = "OLD", Name = "Old", IsActive = false }, _roleOrder }.AsRepository(),
            new List<ApprovingBody> { _registrar, _committee, _syndicate }.AsRepository(),
            new List<Department>
            {
                new() { Id = 2, Code = "CSE", Name = "Computer Science", IsActive = true }, new() { Id = 3, Code = "BBA", Name = "Business", IsActive = true }
            }.AsRepository(),
            new List<UserAccount> { new() { Id = 9, UserName = "officer", DisplayName = "Officer" }, _rahim, _karim }.AsRepository(),
            _appointments.AsRepository(), _parameterValues.AsRepository(),
            new List<Role> { _chairman, _registrarRole, _teacher }.AsRepository(), _userRoles.AsRepository(),
            _curricula.AsRepository(), _equivalences.AsRepository(), _employeeStatuses.AsRepository(),
            _authorities.AsRepository(), _authorityChanges.AsRepository(), _studentStatuses.AsRepository(), _placements.AsRepository(),
            _studentChanges.AsRepository(), _markSchemes.AsRepository(), _reference, _documents, _unitOfWork, _access, _user, _clock, []);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void UseScope(bool isUniversityWide, params int[] departmentIds) =>
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new AccessScopeDto(isUniversityWide, departmentIds, []));

    private ApprovalRequest Request(string referenceNo = "REG-ACT-2027-0001") =>
        new(referenceNo, "ACT", "REG", null, " Prof. Rahman ", _clock.Today, " Acting Registrar ", null, "University", null,
            [new(" rahim ", Roles.DepartmentChairman, 2), new("", "", null)]);

    private ApprovalRequest RoleRequest(string referenceNo = "SYN-ROLE-2027-0001", params ApprovalLineRequest[] lines) =>
        new(referenceNo, "ROLE", "SYN", null, null, _clock.Today, "Appointment", null, "University", null,
            lines.Length == 0 ? [new("rahim", Roles.DepartmentChairman, 2)] : lines);

    private ApprovalRecordRole Line(ApprovalRecord record, UserAccount account, Role role, int? departmentId)
    {
        var line = new ApprovalRecordRole
        {
            Id = _records.SelectMany(r => r.Roles).Count() + 1, ApprovalRecordId = record.Id, ApprovalRecord = record, UserAccountId = account.Id,
            UserAccount = account, RoleId = role.Id, Role = role, DepartmentId = departmentId
        };
        record.Roles.Add(line);
        return line;
    }

    private ApprovalRecord Order(string referenceNo = "SYN-ROLE-2027-0001", bool isCurrent = true)
    {
        var record = Existing(referenceNo, isCurrent: isCurrent);
        (record.ApprovalTypeId, record.ApprovalType, record.ApprovingBodyId, record.ApprovingBody) = (3, _roleOrder, 3, _syndicate);
        return record;
    }

    private UserRole Given(ApprovalRecordRole line)
    {
        var given = new UserRole
        {
            Id = _userRoles.Count + 1, UserAccountId = line.UserAccountId, UserAccount = line.UserAccount, RoleId = line.RoleId, Role = line.Role,
            DepartmentId = line.DepartmentId, StartDate = _clock.Today, CreatedAt = _clock.Now, ApprovalRecordRoleId = line.Id, ApprovalRecordRole = line
        };
        _userRoles.Add(given);
        return given;
    }

    private ApprovalRecord Existing(string referenceNo = "REG-ACT-2027-0001", int? departmentId = null, bool isCurrent = true)
    {
        var record = new ApprovalRecord
        {
            Id = _records.Count + 1, ReferenceNo = referenceNo, ApprovalTypeId = 1, ApprovalType = _acting, ApprovingBodyId = 1,
            ApprovingBody = _registrar, DepartmentId = departmentId, DecisionDate = _clock.Today, Subject = "Order",
            IsCurrent = isCurrent, CreatedBy = 9, Scope = departmentId is null ? ApprovalScope.University : ApprovalScope.OwnDepartment
        };
        _records.Add(record);
        return record;
    }

    private AppointingAuthority InForce(AppointmentKind kind, Role role, ApprovingBody body)
    {
        var entry = new AppointingAuthority
        {
            Id = _authorities.Count + 1, AppointmentKind = kind, RoleId = role.Id, Role = role, ApprovingBodyId = body.Id, ApprovingBody = body,
            Status = AppointingAuthorityStatus.InForce
        };
        _authorities.Add(entry);
        return entry;
    }

    /// <summary>The Registrar's office loses both entries for the Chairman.</summary>
    private void EndRegistrarForChairman()
    {
        foreach (var entry in _authorities.Where(a => a.ApprovingBodyId == _registrar.Id))
            entry.Status = AppointingAuthorityStatus.Ended;
    }

    private static async Task<string> RefusalAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Message;

    [Fact]
    public async Task BR41_A_decision_is_recorded_with_number_approver_date_and_type()
    {
        var id = await _service.RecordAsync(Request(" reg-act-2027-0001"), Token);

        var record = _records.Single(r => r.Id == id);
        Assert.Equal(("REG-ACT-2027-0001", 1, 1, "Prof. Rahman", _clock.Today, "Acting Registrar", true),
            (record.ReferenceNo, record.ApprovalTypeId, record.ApprovingBodyId, record.ApproverName, record.DecisionDate, record.Subject, record.IsCurrent));
        Assert.Null(record.ScannedDocument);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
    }

    [Fact]
    public async Task BR41_A_scanned_copy_is_kept_with_the_record()
    {
        var scan = new FileUpload("order.pdf", [1]);
        var document = new UploadedDocument();
        _documents.SaveWithAsync(scan, DocumentCategoryCodes.ApprovalScan, Arg.Any<Func<UploadedDocument, Task>>(), Token)
            .Returns(call => call.Arg<Func<UploadedDocument, Task>>()(document));

        var id = await _service.RecordAsync(Request() with { Scan = scan }, Token);
        Assert.Same(document, _records.Single().ScannedDocument);

        // A correction may bring a better copy.
        _records.Single().ScannedDocumentId = 44;
        await _service.CorrectAsync(id, "unreadable", Request() with { Scan = scan }, Token);
        Assert.Equal((document, null), (_records.Last().ScannedDocument, _records.Last().ScannedDocumentId));
    }

    [Fact]
    public async Task BR41_Wrong_data_is_refused()
    {
        Existing();

        Assert.Contains("recorded already", await RefusalAsync(() => _service.RecordAsync(Request(), Token)), StringComparison.Ordinal);
        Assert.Contains("format", await RefusalAsync(() => _service.RecordAsync(Request("12/2027"), Token)), StringComparison.Ordinal);
        Assert.Contains("in the future", await RefusalAsync(() => _service.RecordAsync(
            Request("REG-ACT-2027-0002") with { DecisionDate = _clock.Today.AddDays(1) }, Token)), StringComparison.Ordinal);
        Assert.Contains("Choose the department", await RefusalAsync(() => _service.RecordAsync(
            Request("CSE-ACT-2027-0002") with { BodyCode = "ACOM" }, Token)), StringComparison.Ordinal);
        Assert.Contains("Leave the department empty", await RefusalAsync(() => _service.RecordAsync(
            Request("CSE-ACT-2027-0002") with { DepartmentId = 2 }, Token)), StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.RecordAsync(Request() with { TypeCode = "OLD" }, Token));
        Assert.Single(_records);
    }

    [Fact]
    public async Task BR41_An_error_is_corrected_by_a_new_record_that_refers_to_the_old_one()
    {
        var wrong = Existing();
        wrong.ScannedDocumentId = 44;

        var id = await _service.CorrectAsync(wrong.Id, " wrong date ", Request() with { DecisionDate = _clock.Today.AddDays(-1) }, Token);

        var record = _records.Single(r => r.Id == id);
        Assert.Equal((false, _clock.Today), (wrong.IsCurrent, wrong.DecisionDate));
        Assert.Equal((wrong.Id, "wrong date", true, 44, _clock.Today.AddDays(-1)),
            (record.SupersedesId, record.CorrectionReason, record.IsCurrent, record.ScannedDocumentId, record.DecisionDate));
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Token);
    }

    [Fact]
    public async Task BR41_A_corrected_record_is_not_corrected_again()
    {
        var old = Existing(isCurrent: false);
        Existing("REG-ACT-2027-0002");

        Assert.Contains("corrected already", await RefusalAsync(() => _service.CorrectAsync(old.Id, "x", Request(), Token)), StringComparison.Ordinal);
        Assert.Contains("recorded already", await RefusalAsync(() => _service.CorrectAsync(old.Id, "x", Request("REG-ACT-2027-0002"), Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRSEC09_The_newest_record_shows_what_the_decision_authorises()
    {
        var wrong = Existing(isCurrent: false);
        var right = Existing();
        right.SupersedesId = wrong.Id;
        _appointments.Add(new ActingAppointment
        {
            ApprovalRecordId = wrong.Id, UserAccount = new UserAccount { DisplayName = "Rahim" }, Role = new Role { Name = "Registrar" },
            StartDate = _clock.Today, EndDate = _clock.Today.AddDays(2)
        });

        _parameterValues.Add(new ConfigurationParameterValue
        {
            ApprovalRecordId = right.Id, ConfigurationParameter = new ConfigurationParameter { Name = "Maximum duration" }, Value = "8",
            EffectiveFrom = new DateOnly(2028, 1, 1)
        });

        _curricula.Add(new CurriculumVersion
        {
            ApprovalRecordId = right.Id, Program = new UA.Entities.Academics.Program { Code = "BSC-CSE" }, VersionNo = 2, EffectiveFromYear = 2027
        });

        _equivalences.Add(new CurriculumEquivalence
        {
            ApprovalRecordId = right.Id, OldCurriculumVersion = new CurriculumVersion { Program = _curricula[0].Program, VersionNo = 1 },
            NewCurriculumVersion = _curricula[0], VersionNo = 1
        });

        var employee = new Employee { NameEnglish = "Karim" };
        _employeeStatuses.Add(new EmployeeStatusHistory
        {
            Id = 1, ApprovalRecordId = right.Id, Employee = employee, OldStatus = EmployeeStatus.Active, NewStatus = EmployeeStatus.OnLeave,
            EffectiveDate = new DateOnly(2027, 1, 8)
        });
        _employeeStatuses.Add(new EmployeeStatusHistory
        {
            Id = 2, ApprovalRecordId = right.Id, Employee = employee, OldStatus = EmployeeStatus.Active, NewStatus = EmployeeStatus.OnLeave,
            EffectiveDate = new DateOnly(2027, 1, 9), CorrectsId = 1
        });

        _authorityChanges.Add(new AppointingAuthorityChange
        {
            ApprovalRecordId = right.Id, ChangeType = AuthorityChangeType.End,
            AppointingAuthority = _authorities.Single(a => a is { AppointmentKind: AppointmentKind.Acting, ApprovingBodyId: 1 })
        });

        _studentStatuses.Add(new StudentStatusHistory
        {
            ApprovalRecordId = right.Id, StudentId = "24101041", NewStatus = StudentStatus.AwaitingReadmission, EffectiveDate = new DateOnly(2027, 1, 7)
        });
        _placements.Add(new StudentPlacement
        {
            ApprovalRecordId = right.Id, StudentId = "24101042", StartDate = new DateOnly(2027, 1, 6), Section = new Section { Name = "B", Batch = new Batch { AdmissionYear = 2024 } }
        });
        _studentChanges.Add(new StudentRecordChange { ApprovalRecordId = right.Id, StudentId = "24101043", CreatedAt = _clock.Now });
        _markSchemes.Add(new MarkSchemeVersion
        {
            ApprovalRecordId = right.Id, VersionNo = 2, EffectiveFrom = new DateOnly(2027, 7, 1),
            MarkScheme = new MarkScheme { Name = "Theory", Department = new Department { Code = "BBA" } }
        });

        var details = await _service.GetAsync(right.Id, Token);

        Assert.Equal(
            ["Acting Registrar: Rahim, 10 Jan 2027 to 12 Jan 2027", "Maximum duration: 8, from 1 Jan 2028",
                "Mark scheme Theory of BBA, version 2, from 1 Jul 2027", "Curriculum BSC-CSE, version 2, from the batch of 2027",
                "Course equivalences BSC-CSE, version 1 to version 2, table 1", "Status of Karim: On leave, from 9 Jan 2027",
                "Status of student 24101041: Awaiting readmission, from 7 Jan 2027", "Student 24101042: batch 2024, section B, from 6 Jan 2027",
                "Record of student 24101043 changed on 10 Jan 2027",
                "Who may order appointments: end the Registrar for acting Department Chairman, waiting"],
            details.Uses);
        Assert.Equal((wrong.Id, "Officer"), (details.Replaces!.Id, details.RecordedBy));
        Assert.Equal(right.Id, (await _service.GetAsync(wrong.Id, Token)).ReplacedBy!.Id);
    }

    [Fact]
    public async Task SR04_A_department_role_sees_and_records_only_its_own_department()
    {
        UseScope(isUniversityWide: false, 2);
        Existing("CSE-ACT-2027-0001", departmentId: 2);
        var other = Existing("BBA-ACT-2027-0001", departmentId: 3);
        Existing();
        _access.RequireForAsync(Arg.Any<string>(), Arg.Is<int?>(d => d != 2), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));
        _reference.GetDepartmentsAsync(Token).Returns([new DepartmentDto(2, "CSE", "CSE"), new DepartmentDto(3, "BBA", "BBA")]);

        var page = await _service.SearchAsync(new ApprovalSearchRequest(null, null, 1), Token);
        var choices = await _service.GetChoicesAsync(Token);

        Assert.Equal("CSE-ACT-2027-0001", Assert.Single(page.Items).ReferenceNo);
        Assert.Equal(("ACOM", 2), (Assert.Single(choices.Bodies).Code, Assert.Single(choices.Departments).Id));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(other.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenScanAsync(other.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RecordAsync(Request(), Token));

        // Nor by moving the record of another department to the own one.
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CorrectAsync(other.Id, "x",
            Request("CSE-ACT-2027-0005") with { BodyCode = "ACOM", DepartmentId = 2 }, Token));
        Assert.True(other.IsCurrent);
    }

    [Fact]
    public async Task SR04_Reading_is_not_enough_to_record_or_correct()
    {
        var record = Existing();
        _access.RequireAsync(Permissions.ApprovalRecord, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));
        _access.RequireForAsync(Permissions.ApprovalRecord, Arg.Any<int?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        await _service.GetAsync(record.Id, Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetChoicesAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RecordAsync(Request("REG-ACT-2027-0002"), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.CorrectAsync(record.Id, "x", Request(), Token));
        Assert.True(Assert.Single(_records).IsCurrent);
    }

    [Fact]
    public async Task BR41_An_action_needs_a_current_record_of_its_type()
    {
        Existing("REG-ACT-2027-0009", isCurrent: false);
        var record = Existing();

        Assert.Equal(record.Id, await _service.RequireAsync(" reg-act-2027-0001 ", ApprovalTypeCodes.ActingAppointment, 2, cancellationToken: Token));
        Assert.Equal(record.Id, await _service.RequireAsync(record.ReferenceNo, "ACT", null, "REG", Token));
        Assert.Contains("decision of the Registrar", await RefusalAsync(() => _service.RequireAsync(record.ReferenceNo, "ACT", null, "AC", Token)), StringComparison.Ordinal);
        Assert.Contains("There is no approval record", await RefusalAsync(() => _service.RequireAsync("REG-ACT-2027-0009", "ACT", null, null, Token)), StringComparison.Ordinal);
        Assert.Contains("needs the type FEE", await RefusalAsync(() => _service.RequireAsync(record.ReferenceNo, "FEE", null, null, Token)), StringComparison.Ordinal);

        var bba = Existing("BBA-ACT-2027-0001", departmentId: 3);
        Assert.Equal(bba.Id, await _service.RequireAsync(bba.ReferenceNo, "ACT", 3, cancellationToken: Token));
        Assert.Contains("only for the department", await RefusalAsync(() => _service.RequireAsync(bba.ReferenceNo, "ACT", 2, cancellationToken: Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q11_A_decision_records_for_whom_it_counts()
    {
        InForce(AppointmentKind.Acting, _chairman, _committee);
        var id = await _service.RecordAsync(Request(), Token);
        Assert.Equal(ApprovalScope.University, _records.Single(r => r.Id == id).Scope);

        id = await _service.RecordAsync(Request("REG-ACT-2027-0002") with { Scope = "SelectedDepartments", DepartmentIds = [2, 2] }, Token);
        var selected = _records.Single(r => r.Id == id);
        Assert.Equal((ApprovalScope.SelectedDepartments, 2), (selected.Scope, Assert.Single(selected.Departments).DepartmentId));

        id = await _service.RecordAsync(Request("CSE-ACT-2027-0001") with { BodyCode = "ACOM", DepartmentId = 2, Scope = null }, Token);
        Assert.Equal(ApprovalScope.OwnDepartment, _records.Single(r => r.Id == id).Scope);

        Assert.Contains("Choose for whom", await RefusalAsync(() => _service.RecordAsync(Request("REG-ACT-2027-0003") with { Scope = null }, Token)), StringComparison.Ordinal);
        Assert.Contains("at least one department", await RefusalAsync(() =>
            _service.RecordAsync(Request("REG-ACT-2027-0003") with { Scope = "SelectedDepartments" }, Token)), StringComparison.Ordinal);
        Assert.Contains("only for Computer Science", await RefusalAsync(() => _service.RecordAsync(Request("REG-ACT-2027-0003") with
        {
            Scope = "SelectedDepartments", DepartmentIds = [2], Lines = [new("rahim", Roles.DepartmentChairman, 3)]
        }, Token)), StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.RecordAsync(Request("REG-ACT-2027-0003") with { Scope = "SelectedDepartments", DepartmentIds = [42] }, Token));
        Assert.Equal(3, _records.Count);
    }

    [Fact]
    public async Task Q11_A_decision_for_named_departments_authorises_only_them()
    {
        var record = Existing();
        record.Scope = ApprovalScope.SelectedDepartments;
        record.Departments.Add(new ApprovalRecordDepartment { DepartmentId = 2, Department = new Department { Name = "Computer Science" } });
        var old = Existing("REG-ACT-2027-0002");
        old.Scope = null;

        Assert.Equal(record.Id, await _service.RequireAsync(record.ReferenceNo, "ACT", 2, cancellationToken: Token));
        Assert.Contains("only for Computer Science", await RefusalAsync(() => _service.RequireAsync(record.ReferenceNo, "ACT", 3, cancellationToken: Token)), StringComparison.Ordinal);
        Assert.Contains("not for the whole university", await RefusalAsync(() => _service.RequireAsync(record.ReferenceNo, "ACT", null, cancellationToken: Token)), StringComparison.Ordinal);
        Assert.Contains("authorises nothing new", await RefusalAsync(() => _service.RequireAsync(old.ReferenceNo, "ACT", 2, cancellationToken: Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q10_An_order_names_existing_persons_in_roles_of_its_type()
    {
        var id = await _service.RecordAsync(RoleRequest(), Token);
        var line = Assert.Single(_records.Single(r => r.Id == id).Roles);
        Assert.Equal((7, 5, 2), (line.UserAccountId, line.RoleId, line.DepartmentId));

        Assert.Contains("Enter at least one line", await RefusalAsync(() => _service.RecordAsync(Request("REG-ACT-2027-0005") with { Lines = [] }, Token)), StringComparison.Ordinal);
        Assert.Contains("no account with the user name nobody", await RefusalAsync(() =>
            _service.RecordAsync(RoleRequest("SYN-ROLE-2027-0002", new ApprovalLineRequest("nobody", Roles.DepartmentChairman, 2)), Token)), StringComparison.Ordinal);
        Assert.Contains("given without an order", await RefusalAsync(() =>
            _service.RecordAsync(RoleRequest("SYN-ROLE-2027-0002", new ApprovalLineRequest("rahim", Roles.Teacher, 2)), Token)), StringComparison.Ordinal);
        Assert.Contains("may not order the appointment of Registrar. Only the Syndicate may", await RefusalAsync(() => _service.RecordAsync(
            RoleRequest("REG-ROLE-2027-0002", new ApprovalLineRequest("rahim", Roles.Registrar, null)) with { BodyCode = "REG" }, Token)), StringComparison.Ordinal);
        Assert.Contains("there twice", await RefusalAsync(() => _service.RecordAsync(RoleRequest("SYN-ROLE-2027-0002",
            new ApprovalLineRequest("rahim", Roles.DepartmentChairman, 2), new ApprovalLineRequest("rahim", Roles.DepartmentChairman, 2)), Token)), StringComparison.Ordinal);

        _user.UserId = 7;
        Assert.Contains("gives you a role", await RefusalAsync(() => _service.RecordAsync(RoleRequest("SYN-ROLE-2027-0002"), Token)), StringComparison.Ordinal);
        Assert.Single(_records);
    }

    [Fact]
    public async Task Q10_A_privileged_role_needs_a_free_line_of_an_independent_order()
    {
        var order = Order();
        var line = Line(order, _rahim, _chairman, 2);

        Assert.Equal(line.Id, await _service.RequireRoleOrderAsync(" syn-role-2027-0001", 7, _chairman, 2, Token));
        Assert.Contains("does not name this person", await RefusalAsync(() => _service.RequireRoleOrderAsync(order.ReferenceNo, 8, _chairman, 2, Token)), StringComparison.Ordinal);
        Assert.Contains("does not name this person", await RefusalAsync(() => _service.RequireRoleOrderAsync(order.ReferenceNo, 7, _chairman, 3, Token)), StringComparison.Ordinal);
        Assert.Contains("needs the type ROLE", await RefusalAsync(() => _service.RequireRoleOrderAsync(Existing().ReferenceNo, 7, _chairman, 2, Token)), StringComparison.Ordinal);

        _user.UserId = 9; // the administrator recorded the order
        Assert.Contains("recorded this order yourself", await RefusalAsync(() => _service.RequireRoleOrderAsync(order.ReferenceNo, 7, _chairman, 2, Token)), StringComparison.Ordinal);
        order.CreatedBy = null;
        Assert.Contains("Nobody is known", await RefusalAsync(() => _service.RequireRoleOrderAsync(order.ReferenceNo, 7, _chairman, 2, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q10_The_administrator_may_record_the_order_for_the_first_Registrar_only()
    {
        _user.UserId = 9;
        var order = Order();
        Line(order, _karim, _registrarRole, null);

        await _service.RequireRoleOrderAsync(order.ReferenceNo, 8, _registrarRole, null, Token);

        // Once anybody was given the role, even if it never started, the exception ends for good.
        _userRoles.Add(new UserRole { Role = _registrarRole, RoleId = 11, StartDate = _clock.Today, RevokedAt = _clock.Now });
        Assert.Contains("recorded this order yourself", await RefusalAsync(() => _service.RequireRoleOrderAsync(order.ReferenceNo, 8, _registrarRole, null, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q10_A_line_gives_its_role_once_also_after_the_order_is_corrected()
    {
        var wrong = Order(isCurrent: false);
        var given = Given(Line(wrong, _rahim, _chairman, 2));
        var right = Order("SYN-ROLE-2027-0002");
        right.SupersedesId = wrong.Id;
        Line(right, _rahim, _chairman, 2);

        Assert.Contains("has given this role", await RefusalAsync(() => _service.RequireRoleOrderAsync(right.ReferenceNo, 7, _chairman, 2, Token)), StringComparison.Ordinal);

        given.RevokedAt = _clock.Now; // an entry mistake, put right on the same day
        await _service.RequireRoleOrderAsync(right.ReferenceNo, 7, _chairman, 2, Token);
    }

    [Fact]
    public async Task Q10_A_correction_keeps_every_line_whose_role_is_in_force()
    {
        var order = Order();
        Given(Line(order, _rahim, _chairman, 2));

        Assert.Contains("Rahim holds the role Department Chairman", await RefusalAsync(() => _service.CorrectAsync(order.Id, "wrong person",
            RoleRequest(lines: new ApprovalLineRequest("karim", Roles.DepartmentChairman, 2)), Token)), StringComparison.Ordinal);
        Assert.True(order.IsCurrent);

        await _service.CorrectAsync(order.Id, "second person", RoleRequest(lines:
            [new ApprovalLineRequest("rahim", Roles.DepartmentChairman, 2), new ApprovalLineRequest("karim", Roles.DepartmentChairman, 3)]), Token);
        Assert.False(order.IsCurrent);
    }

    [Fact]
    public async Task FRSEC05_An_acting_appointment_needs_an_order_that_names_the_person_and_the_office()
    {
        var old = Existing();
        Assert.Contains("recorded before the system asked whom", await RefusalAsync(() =>
            _service.RequireActingOrderAsync(old.ReferenceNo, 7, 5, 2, Token)), StringComparison.Ordinal);

        var order = Existing("REG-ACT-2027-0002");
        Line(order, _rahim, _chairman, 2);
        Assert.Equal(order.Id, await _service.RequireActingOrderAsync(order.ReferenceNo, 7, 5, 2, Token));
        Assert.Contains("does not name this person as acting Department Chairman", await RefusalAsync(() =>
            _service.RequireActingOrderAsync(order.ReferenceNo, 8, 5, 2, Token)), StringComparison.Ordinal);

        _user.UserId = 9;
        Assert.Contains("recorded this order yourself", await RefusalAsync(() =>
            _service.RequireActingOrderAsync(order.ReferenceNo, 7, 5, 2, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR12_Using_a_line_saves_the_order_too_so_a_correction_at_the_same_moment_conflicts()
    {
        var order = Order();
        Line(order, _rahim, _chairman, 2);

        await _service.RequireRoleOrderAsync(order.ReferenceNo, 7, _chairman, 2, Token);
        Assert.Equal(_clock.Now, order.UpdatedAt);

        order.UpdatedAt = null;
        var acting = Existing("REG-ACT-2027-0002");
        Line(acting, _rahim, _chairman, 2);
        await _service.RequireActingOrderAsync(acting.ReferenceNo, 7, 5, 2, Token);
        Assert.Equal(_clock.Now, acting.UpdatedAt);
    }

    [Fact]
    public async Task Q12_The_body_of_an_acting_order_must_be_on_the_list_when_it_is_recorded_and_when_it_is_used()
    {
        // Q-19: never the Registrar for an acting Registrar.
        Assert.Contains("rahim: The Registrar may not order the appointment of acting Registrar. Only the Syndicate may.", await RefusalAsync(() =>
            _service.RecordAsync(Request() with { Lines = [new("rahim", Roles.Registrar, null)] }, Token)), StringComparison.Ordinal);
        Assert.Empty(_records);

        var order = Existing();
        Line(order, _rahim, _chairman, 2);
        await _service.RequireActingOrderAsync(order.ReferenceNo, 7, 5, 2, Token);

        EndRegistrarForChairman();
        Assert.Contains("Only the Syndicate may", await RefusalAsync(() =>
            _service.RequireActingOrderAsync(order.ReferenceNo, 7, 5, 2, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q23_A_role_order_recorded_earlier_gives_no_new_role_once_its_body_has_left_the_list()
    {
        var order = Order("REG-ROLE-2027-0001");
        (order.ApprovingBodyId, order.ApprovingBody) = (_registrar.Id, _registrar);
        Line(order, _rahim, _chairman, 2);
        await _service.RequireRoleOrderAsync(order.ReferenceNo, 7, _chairman, 2, Token);

        // An entry for acting appointments never allows a permanent one.
        _authorities.Single(a => a.AppointmentKind == AppointmentKind.Permanent && a.ApprovingBodyId == _registrar.Id).Status = AppointingAuthorityStatus.Ended;
        Assert.Contains("The Registrar may not order the appointment of Department Chairman", await RefusalAsync(() =>
            _service.RequireRoleOrderAsync(order.ReferenceNo, 7, _chairman, 2, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Q12_A_proposed_entry_does_not_count_yet()
    {
        InForce(AppointmentKind.Acting, _registrarRole, _registrar).Status = AppointingAuthorityStatus.Proposed;

        Assert.Contains("Only the Syndicate may", await RefusalAsync(() =>
            _service.RecordAsync(Request() with { Lines = [new("rahim", Roles.Registrar, null)] }, Token)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR41_The_order_behind_a_running_appointment_can_be_corrected_after_its_body_left_the_list()
    {
        var order = Existing();
        Line(order, _rahim, _chairman, 2);
        _appointments.Add(new ActingAppointment
        {
            ApprovalRecordId = order.Id, UserAccountId = 7, UserAccount = _rahim, RoleId = 5, Role = _chairman, DepartmentId = 2,
            StartDate = _clock.Today, EndDate = _clock.Today.AddDays(5)
        });
        EndRegistrarForChairman();

        // A new line is checked, also in a correction.
        Assert.Contains("karim: The Registrar may not", await RefusalAsync(() => _service.CorrectAsync(order.Id, "one more", Request() with
        {
            Lines = [new("rahim", Roles.DepartmentChairman, 2), new("karim", Roles.DepartmentChairman, 3)]
        }, Token)), StringComparison.Ordinal);
        Assert.True(order.IsCurrent);

        var corrected = await _service.CorrectAsync(order.Id, "wrong date", Request() with { DecisionDate = _clock.Today.AddDays(-1) }, Token);

        // Also a second time: the appointment stays linked to the first version.
        _records.Single(r => r.Id == corrected).ApprovingBody = _registrar;
        await _service.CorrectAsync(corrected, "wrong subject", Request(), Token);
        Assert.Equal(3, _records.Count);
    }

    [Fact]
    public async Task BR41_A_line_is_checked_again_when_another_body_or_no_earlier_use_stands_behind_it()
    {
        var unused = Existing();
        Line(unused, _rahim, _chairman, 2);
        EndRegistrarForChairman();
        Assert.Contains("The Registrar may not", await RefusalAsync(() =>
            _service.CorrectAsync(unused.Id, "wrong date", Request(), Token)), StringComparison.Ordinal);

        var ofSyndicate = Order("SYN-ROLE-2027-0001");
        Given(Line(ofSyndicate, _rahim, _chairman, 2));
        Assert.Contains("The Registrar may not", await RefusalAsync(() => _service.CorrectAsync(ofSyndicate.Id, "wrong body",
            RoleRequest("REG-ROLE-2027-0001") with { BodyCode = "REG" }, Token)), StringComparison.Ordinal);
    }
}
