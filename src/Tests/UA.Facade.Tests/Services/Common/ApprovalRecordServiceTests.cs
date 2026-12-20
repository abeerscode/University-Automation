using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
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
    private readonly List<ApprovalRecord> _records = [];
    private readonly List<ActingAppointment> _appointments = [];
    private readonly List<ConfigurationParameterValue> _parameterValues = [];
    private readonly ApprovalRecordService _service;

    public ApprovalRecordServiceTests()
    {
        UseScope(isUniversityWide: true);
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Task>>()());
        _service = new ApprovalRecordService(_records.AsRepository(),
            new List<ApprovalType> { _acting, new() { Id = 2, Code = "OLD", Name = "Old", IsActive = false } }.AsRepository(),
            new List<ApprovingBody> { _registrar, _committee }.AsRepository(),
            new List<Department> { new() { Id = 2, Code = "CSE" }, new() { Id = 3, Code = "BBA" } }.AsRepository(),
            new List<UserAccount> { new() { Id = 9, DisplayName = "Officer" } }.AsRepository(), _appointments.AsRepository(),
            _parameterValues.AsRepository(),
            _reference, _documents, _unitOfWork, _access, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void UseScope(bool isUniversityWide, params int[] departmentIds) =>
        _access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new AccessScopeDto(isUniversityWide, departmentIds, []));

    private ApprovalRequest Request(string referenceNo = "REG-ACT-2027-0001") =>
        new(referenceNo, "ACT", "REG", null, " Prof. Rahman ", _clock.Today, " Acting Registrar ", null);

    private ApprovalRecord Existing(string referenceNo = "REG-ACT-2027-0001", int? departmentId = null, bool isCurrent = true)
    {
        var record = new ApprovalRecord
        {
            Id = _records.Count + 1, ReferenceNo = referenceNo, ApprovalTypeId = 1, ApprovalType = _acting, ApprovingBodyId = 1,
            ApprovingBody = _registrar, DepartmentId = departmentId, DecisionDate = _clock.Today, Subject = "Order",
            IsCurrent = isCurrent, CreatedBy = 9
        };
        _records.Add(record);
        return record;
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

        var details = await _service.GetAsync(right.Id, Token);

        Assert.Equal(["Acting Registrar: Rahim, 10 Jan 2027 to 12 Jan 2027", "Maximum duration: 8, from 1 Jan 2028"], details.Uses);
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
}
