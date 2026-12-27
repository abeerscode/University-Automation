using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class ParameterAdministrationServiceTests
{
    private const int Credits = 1;
    private const int Timeout = 2;
    private const int CreditsMax = 3;

    private static readonly DateOnly NextBatch = new(2028, 1, 1);

    private readonly FixedClock _clock = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly AuditContext _auditContext = new();
    private readonly List<ConfigurationParameter> _parameters = [];
    private readonly List<ConfigurationParameterValue> _values = [];
    private readonly List<Batch> _batches = [];
    private readonly List<Program> _programs = [new() { Id = 1, DepartmentId = 1 }, new() { Id = 2, DepartmentId = 2 }];
    private readonly IRepository<Program> _programRepository;
    private readonly IRepository<ConfigurationParameter> _parameterRepository;
    private readonly ParameterAdministrationService _service;

    public ParameterAdministrationServiceTests()
    {
        var council = new ApprovingBody { Id = 2, Code = "AC", Name = "Academic Council" };
        var chairman = new Role { Code = Roles.DepartmentChairman, Name = "Department Chairman" };
        Add(Credits, ParameterCodes.SemesterCreditsMin, "Minimum credits", "15", "credits", chairman, ParameterAppliesFrom.NextBatch, council, true);
        Add(Timeout, ParameterCodes.SessionTimeoutMinutes, "Session timeout", "30", "minutes",
            new Role { Code = Roles.SystemAdministrator, Name = "System Administrator" }, ParameterAppliesFrom.Immediately, null, false);
        Add(CreditsMax, ParameterCodes.SemesterCreditsMax, "Maximum credits", "25", "credits", chairman, ParameterAppliesFrom.NextBatch, council, true);

        var reference = Substitute.For<IReferenceDataService>();
        reference.GetDepartmentsAsync(Arg.Any<CancellationToken>())
            .Returns([new DepartmentDto(1, "CSE", "Computer Science"), new DepartmentDto(2, "BBA", "Business")]);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(call => call.Arg<Func<Task>>()());
        _approvals.RequireAsync("AC-PAR-2027-0001", ApprovalTypeCodes.ParameterChange, 1, "AC", Arg.Any<CancellationToken>()).Returns(31);
        _access.FindScopeAsync(Permissions.ParameterManage, Roles.DepartmentChairman, Arg.Any<CancellationToken>())
            .Returns(new AccessScopeDto(false, [1], [Roles.DepartmentChairman]));
        _access.FindScopeAsync(Permissions.ParameterManage, Roles.SystemAdministrator, Arg.Any<CancellationToken>())
            .Returns(new AccessScopeDto(false, [], []));
        _parameterRepository = _parameters.AsRepository();
        _programRepository = _programs.AsRepository();
        _service = new ParameterAdministrationService(_parameterRepository, _values.AsRepository(),
            new List<UserAccount> { new() { Id = 9, DisplayName = "Prof. Rahman" } }.AsRepository(), _batches.AsRepository(), _programRepository, reference, _approvals, _unitOfWork,
            _access, _auditContext, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ParameterChange CreditsChange(string value = "16", int lastVersionNo = 0) =>
        new(Credits, 1, lastVersionNo, value, "AC-PAR-2027-0001", " Council meeting ");

    private static ParameterChange TimeoutChange(string value = "15", int lastVersionNo = 1) => new(Timeout, null, lastVersionNo, value, null, " ");

    private void Add(int id, string code, string name, string value, string unit, Role owner, ParameterAppliesFrom appliesFrom, ApprovingBody? body, bool isPerDepartment)
    {
        var parameter = new ConfigurationParameter
        {
            Id = id, Code = code, Name = name, Unit = unit, OwnerRole = owner, AppliesFrom = appliesFrom, AuthorityBody = body,
            IsPerDepartment = isPerDepartment, DataType = ParameterDataType.Integer, RequirementId = "BR-06"
        };
        _parameters.Add(parameter);
        if (id == Timeout)
            (parameter.MinValue, parameter.MaxValue) = (5, 30);
        AddValue(parameter, null, 1, value, new DateOnly(2000, 1, 1));
    }

    private ConfigurationParameterValue AddValue(ConfigurationParameter parameter, int? departmentId, int versionNo, string value, DateOnly from)
    {
        var row = new ConfigurationParameterValue
        {
            Id = _values.Count + 1, ConfigurationParameterId = parameter.Id, ConfigurationParameter = parameter, DepartmentId = departmentId,
            VersionNo = versionNo, Value = value, EffectiveFrom = from, CreatedBy = departmentId is null ? null : 9
        };
        _values.Add(row);
        parameter.Values.Add(row);
        return row;
    }

    private async Task<string> RefusalAsync(ParameterChange change) =>
        (await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangeAsync(change, Token))).Message;

    [Fact]
    public async Task FRSEC08_A_change_is_a_new_version_from_the_next_batch_with_its_approval()
    {
        Assert.Equal(NextBatch, await _service.ChangeAsync(CreditsChange(), Token));

        var added = _values.Last();
        Assert.Equal((Credits, 1, 1, "16", NextBatch, 31, "Council meeting"),
            (added.ConfigurationParameterId, added.DepartmentId, added.VersionNo, added.Value, added.EffectiveFrom, added.ApprovalRecordId, added.Reason));
        Assert.Null(added.SupersedesId);
        Assert.Equal("15", _values[0].Value);
        Assert.True(_values[0].IsCurrent);
        await _access.Received(1).RequireRoleForAsync(Permissions.ParameterManage, Roles.DepartmentChairman, 1, Token);
    }

    [Fact]
    public async Task FRSEC08_A_planned_change_is_replaced_by_a_newer_one_and_stays_in_the_history()
    {
        var planned = AddValue(_parameters[0], 1, 1, "16", NextBatch);

        await _service.ChangeAsync(CreditsChange("17", lastVersionNo: 1), Token);

        var added = _values.Last();
        Assert.Equal((2, "17", planned.Id, true), (added.VersionNo, added.Value, added.SupersedesId, added.IsCurrent));
        Assert.False(planned.IsCurrent);
    }

    [Fact]
    public async Task FRSEC08_A_security_setting_applies_at_once_and_the_log_shows_the_previous_value()
    {
        Assert.Equal(_clock.Today, await _service.ChangeAsync(TimeoutChange(), Token));
        Assert.Equal("Session timeout: 30 minutes changed to 15 minutes, from 10 Jan 2027", _auditContext.Summary);

        // A second change on the same day replaces the first.
        _parameters[1].Values.Add(_values.Last());
        _values.Last().ConfigurationParameter = _parameters[1];
        await _service.ChangeAsync(TimeoutChange("20", lastVersionNo: 2), Token);
        Assert.Equal(("20", 3), (_values.Last().Value, _values.Last().VersionNo));
        Assert.Equal("Session timeout: 15 minutes changed to 20 minutes, from 10 Jan 2027", _auditContext.Summary);
        Assert.Single(_values, v => v.ConfigurationParameterId == Timeout && v.EffectiveFrom == _clock.Today && v.IsCurrent);
    }

    [Fact]
    public async Task BR41_A_parameter_with_an_authority_needs_its_decision()
    {
        Assert.Contains("Academic Council approves", await RefusalAsync(CreditsChange() with { ReferenceNo = " " }), StringComparison.Ordinal);

        _approvals.RequireAsync("X", Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new BusinessRuleException("BR-41", "none"));
        Assert.Equal("none", await RefusalAsync(CreditsChange() with { ReferenceNo = "X" }));
        Assert.Equal(3, _values.Count);
    }

    [Fact]
    public async Task FRSEC08_A_wrong_or_present_value_is_refused()
    {
        Assert.Contains("not a value", await RefusalAsync(TimeoutChange("soon")), StringComparison.Ordinal);
        Assert.Contains("too low", await RefusalAsync(TimeoutChange("0")), StringComparison.Ordinal);
        Assert.Contains("present value", await RefusalAsync(TimeoutChange("030")), StringComparison.Ordinal);
        Assert.Contains("higher than 25", await RefusalAsync(CreditsChange("26")), StringComparison.Ordinal);
        Assert.Contains("whole university", await RefusalAsync(TimeoutChange() with { DepartmentId = 1 }), StringComparison.Ordinal);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ChangeAsync(CreditsChange() with { DepartmentId = 9 }, Token));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.ChangeAsync(CreditsChange() with { ParameterId = 99 }, Token));
        Assert.Equal(3, _values.Count);
    }

    [Fact]
    public async Task FRSEC08_A_large_change_waits_for_the_confirmation_of_that_value()
    {
        var change = TimeoutChange("14");

        Assert.Contains("from 30 minutes to 14 minutes", await _service.FindWarningAsync(change, Token), StringComparison.Ordinal);
        Assert.Contains("unusually large", await RefusalAsync(change), StringComparison.Ordinal);
        Assert.Contains("unusually large", await RefusalAsync(change with { ConfirmedValue = "15" }), StringComparison.Ordinal);
        Assert.Null(await _service.FindWarningAsync(TimeoutChange("soon"), Token));
        Assert.Null(await _service.FindWarningAsync(TimeoutChange("90"), Token)); // refused anyway
        Assert.Null(await _service.FindWarningAsync(TimeoutChange(), Token)); // half is not less than half

        Assert.Null(await _service.FindWarningAsync(change with { ConfirmedValue = " 14 " }, Token));
        await _service.ChangeAsync(change with { ConfirmedValue = "14" }, Token);
        Assert.Equal("14", _values.Last().Value);
    }

    [Fact]
    public async Task FRACA06_The_seats_of_a_batch_that_is_made_no_longer_change()
    {
        Add(4, ParameterCodes.SeatsPerIntake, "Seats", "120", "seats", new Role { Code = Roles.AdmissionCommittee, Name = "Admission Committee" },
            ParameterAppliesFrom.NextBatch, null, true);
        _batches.Add(new Batch { AdmissionYear = 2028, Program = new Program { DepartmentId = 1 } });

        Assert.Contains("batch of 2028", await RefusalAsync(new ParameterChange(4, 1, 0, "130", null, null)), StringComparison.Ordinal);
        Assert.Contains("batch of 2028", await RefusalAsync(new ParameterChange(4, null, 1, "130", null, null)), StringComparison.Ordinal);

        await _service.ChangeAsync(new ParameterChange(4, 2, 0, "130", null, null), Token); // the other department has no batch yet
        AddValue(_parameters.Single(p => p.Id == 4), 1, 1, "110", new DateOnly(2026, 1, 1)); // department 1 no longer follows the university
        await _service.ChangeAsync(new ParameterChange(4, null, 1, "140", null, null), Token);
        Assert.Equal("140", _values.Last().Value);
    }

    [Fact]
    public async Task SR12_A_change_of_the_seats_writes_the_programs_so_that_a_batch_made_at_the_same_moment_conflicts()
    {
        Add(4, ParameterCodes.SeatsPerIntake, "Seats", "120", "seats", new Role { Code = Roles.AdmissionCommittee, Name = "Admission Committee" },
            ParameterAppliesFrom.NextBatch, null, true);

        await _service.ChangeAsync(new ParameterChange(4, 2, 0, "130", null, null), Token);
        _programRepository.Received(1).Update(_programs[1]);
        _programRepository.DidNotReceive().Update(_programs[0]);

        await _service.ChangeAsync(new ParameterChange(4, null, 1, "110", null, null), Token);
        _programRepository.Received(1).Update(_programs[0]);
    }

    [Fact]
    public async Task BR09_The_registration_days_fit_the_last_registration_day()
    {
        var registrar = new Role { Code = Roles.Registrar, Name = "Registrar" };
        Add(4, ParameterCodes.RegistrationDays, "Registration", "5", "working days", registrar, ParameterAppliesFrom.NextSemester, null, false);
        Add(5, ParameterCodes.LateRegistrationDays, "Late registration", "5", "working days", registrar, ParameterAppliesFrom.NextSemester, null, false);
        Add(6, ParameterCodes.LastRegistrationDay, "Last registration day", "15", "working days", registrar, ParameterAppliesFrom.NextSemester, null, false);

        Assert.Contains("together take longer", await RefusalAsync(new ParameterChange(6, null, 1, "9", null, null)), StringComparison.Ordinal);
        await _service.ChangeAsync(new ParameterChange(4, null, 1, "10", null, null), Token);
        Assert.Equal("10", _values.Last().Value);
        _parameterRepository.Received().Update(_parameters.Single(p => p.Id == 6));
    }

    [Fact]
    public async Task FRSEC08_A_university_value_also_fits_the_own_values_of_the_departments()
    {
        _approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(31);
        AddValue(_parameters[2], 1, 1, "20", new DateOnly(2026, 1, 1)).Department = new Department { Id = 1, Name = "Computer Science" };
        var change = CreditsChange("22", lastVersionNo: 1) with { DepartmentId = null };

        Assert.StartsWith("Computer Science has a value of its own. The value is higher than 20", await RefusalAsync(change), StringComparison.Ordinal);

        AddValue(_parameters[0], 1, 1, "16", new DateOnly(2026, 1, 1)); // the department no longer follows the university
        await _service.ChangeAsync(change, Token);
        Assert.Equal("22", _values.Last().Value);
    }

    [Fact]
    public async Task SR12_A_change_by_someone_else_in_the_meantime_is_not_overwritten()
    {
        AddValue(_parameters[0], 1, 1, "17", NextBatch);

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.ChangeAsync(CreditsChange(), Token));
        Assert.Equal(4, _values.Count);
    }

    [Fact]
    public async Task SR12_Changes_of_a_pair_at_the_same_moment_conflict_on_one_row()
    {
        _approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(31);

        await _service.ChangeAsync(CreditsChange(), Token);
        _values.Last().ConfigurationParameter = _parameters[0]; // the database does this
        await _service.ChangeAsync(CreditsChange("24") with { ParameterId = CreditsMax }, Token);
        await _service.ChangeAsync(TimeoutChange(), Token);

        // The same row for both, and none for a parameter without a partner.
        _parameterRepository.Received(2).Update(_parameters[2]);
        _parameterRepository.ReceivedWithAnyArgs(2).Update(default!);
    }

    [Fact]
    public async Task SR04_Only_the_owner_changes_a_parameter_and_only_a_permitted_role_sees_it()
    {
        _access.RequireRoleForAsync(Permissions.ParameterManage, Roles.DepartmentChairman, 2, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));
        _access.RequireAsync(Permissions.ParameterView, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ChangeAsync(CreditsChange() with { DepartmentId = 2 }, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(Credits, Token));
        Assert.Equal(3, _values.Count);
    }

    [Fact]
    public async Task UI39_The_list_offers_a_change_only_to_the_role_that_owns_the_parameter()
    {
        // The Chairman of CSE: the parameters of the departments, not the one of the System Administrator.
        Assert.Equal([Credits, CreditsMax], await EditableAsync());

        _access.FindScopeAsync(Permissions.ParameterManage, Roles.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [], []));
        _access.FindScopeAsync(Permissions.ParameterManage, Roles.SystemAdministrator, Arg.Any<CancellationToken>())
            .Returns(new AccessScopeDto(true, [], [Roles.SystemAdministrator]));
        Assert.Equal([Timeout], await EditableAsync());

        async Task<IEnumerable<int>> EditableAsync() => (await _service.ListAsync(Token)).Where(p => p.MayEdit).Select(p => p.Id).Order();
    }

    [Fact]
    public async Task FRSEC08_The_page_shows_each_department_with_its_versions_and_who_may_change()
    {
        AddValue(_parameters[0], 1, 1, "16", new DateOnly(2026, 1, 1));
        AddValue(_parameters[0], 1, 2, "18", NextBatch);

        var details = await _service.GetAsync(Credits, Token);

        Assert.Equal(("Academic Council", NextBatch), (details.AuthorityBody, details.EffectiveFrom));
        var (university, cse, bba) = (details.Scopes[0], details.Scopes[1], details.Scopes[2]);
        Assert.Equal(("15 credits", true, false, 1), (university.Value, university.IsOwnValue, university.MayChange, university.LastVersionNo));
        Assert.Equal(("16 credits", true, true, 2), (cse.Value, cse.IsOwnValue, cse.MayChange, cse.LastVersionNo));
        Assert.Equal(("15 credits", false, false, 0), (bba.Value, bba.IsOwnValue, bba.MayChange, bba.LastVersionNo));
        Assert.Equal(["Upcoming", "In force"], cse.Versions.Select(v => v.State));
        Assert.Equal(("System", "Prof. Rahman"), (university.Versions[0].ChangedBy, cse.Versions[0].ChangedBy));
        Assert.Equal(["ACA", "SEC", "ACA"], (await _service.ListAsync(Token)).Select(p => p.ModuleCode));
    }
}
