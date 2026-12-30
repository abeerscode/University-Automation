using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Administration;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Common;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Finance;

/// <summary>FR-FIN-16: the reports read the ledgers, and add up to them.</summary>
public class FinanceReportServiceTests
{
    private readonly Campus _campus = new();
    private readonly FakeUser _user = new(41);
    private readonly List<ExportTable> _files = [];
    private readonly IAuditLogWriter _auditLog = Substitute.For<IAuditLogWriter>();
    private readonly FinanceReportService _service;

    public FinanceReportServiceTests()
    {
        _campus.Program.Department.Id = Cse;
        _campus.Allow(Permissions.FinanceReportView, Permissions.FinanceReportExport, Permissions.WaiverView, Permissions.DueExport);
        Reach(true);
        var writer = Substitute.For<IExportFileWriter>();
        writer.Supports(ExportFormat.Csv).Returns(true);
        writer.Write(Arg.Do<ExportTable>(_files.Add), Arg.Any<ExportFormat>()).Returns(new FileDownload("x.csv", "text/csv", []));
        _service = new FinanceReportService(_campus.Payments.AsRepository(), _campus.Refunds.AsRepository(), Dues(), _campus.Waivers.AsRepository(), new List<GatewayPayment>().AsRepository(),
            _campus.Receipts.AsRepository(), _campus.Terms.AsRepository(), Substitute.For<IReferenceDataService>(), new Exporter(_campus.Access, writer, _auditLog, _campus.UnitOfWork, _campus.Clock),
            _campus.Access, _user, _campus.Clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private readonly List<Due> _dues = [];

    private DataAccess.Interface.Common.IRepository<Due> Dues()
    {
        _campus.Saving = () =>
        {
            foreach (var due in _campus.Accounts.SelectMany(a => a.Dues))
                Track(_dues, due);
        };
        return _dues.AsRepository();
    }

    /// <summary>The rights of the Accountant, or of a department that sees only its own students.</summary>
    private void Reach(bool isUniversityWide, params int[] departments)
    {
        foreach (var permission in new[] { Permissions.DueView, Permissions.DueExport })
            _campus.Access.RequireAsync(permission, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(isUniversityWide, departments, []));
    }

    private Task<CollectionReportDto> CollectAsync(string by) => _service.GetCollectionAsync(new CollectionRequest(new(2027, 1, 1), new(2027, 1, 31), null, by), Token);

    [Fact]
    public async Task FRFIN16_The_collection_counts_what_was_received_whatever_way_it_is_grouped()
    {
        var retake = await _campus.ChargeAsync(Nusrat);
        await _campus.PayAsync(Nusrat, 1000, retake); // 200 stay as credit
        _campus.Clock.Now = At(2027, 1, 4);
        (await _campus.PayAsync(Rafid, 500)).Channel = PaymentChannel.Online;
        (await _campus.PayAsync(Rafid, 90)).ReversedAt = _campus.Clock.Now; // typed wrongly

        var days = await CollectAsync("Day");
        Assert.Equal([(new DateOnly(2027, 1, 3), 1000m, 0m), (new DateOnly(2027, 1, 4), 0m, 500m)], days.Rows.Select(r => (r.Day!.Value, r.BankBooth, r.Online)));
        Assert.Equal((1000m, 500m, 1500m, 0m), (days.BankBooth, days.Online, days.Total, days.Refunded));

        var fees = await CollectAsync("FeeType");
        Assert.Equal([("Retake fee", 800m), ("Not used for a fee: credit or refunded", 700m)], fees.Rows.Select(r => (r.Name, r.Total)));
        Assert.Equal([("CSE", 2, 1500m)], (await CollectAsync("Department")).Rows.Select(r => (r.Name, r.Payments, r.Total)));
    }

    [Fact]
    public async Task FRFIN16_The_days_of_the_collection_are_checked()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.GetCollectionAsync(new CollectionRequest(new(2027, 1, 2), new(2027, 1, 1), null, "Day"), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.GetCollectionAsync(new CollectionRequest(new(2026, 1, 1), new(2027, 1, 2), null, "Day"), Token));
        await _service.GetCollectionAsync(new CollectionRequest(new(2026, 1, 1), new(2027, 1, 1), null, "Day"), Token);
        Assert.Equal(new DateOnly(2027, 1, 1), (await _service.GetCollectionAsync(null, Token)).From); // this month
    }

    [Fact]
    public async Task FRFIN16_The_dues_list_shows_what_is_left_to_pay_and_who_is_late()
    {
        var retake = await _campus.ChargeAsync(Nusrat, dueDate: new(2027, 1, 2));
        await _campus.PayAsync(Nusrat, 300, retake); // a due is paid in full, so this is a credit
        await _campus.ChargeAsync(Rafid, dueDate: new(2027, 1, 3)); // today is not late

        var all = await _service.GetDuesAsync(new DuesRequest(null, null, null, false), Token);
        Assert.Equal((1600m, 800m, 1), (all.ToPay, all.Overdue, all.Defaulters));
        Assert.Equal([(Nusrat, 800m), (Rafid, 800m)], all.Students!.Items.Select(s => (s.StudentId, s.ToPay)));
        Assert.Equal([Nusrat], (await _service.GetDuesAsync(new DuesRequest(null, null, null, true), Token)).Students!.Items.Select(s => s.StudentId));
        Assert.Equal([Rafid], (await _service.GetDuesAsync(new DuesRequest(null, null, null, false, "Rafid"), Token)).Students!.Items.Select(s => s.StudentId));

        var section = Assert.Single((await _service.GetDuesAsync(new DuesRequest(null, null, null, false, BySection: true), Token)).Sections!.Items);
        Assert.Equal(("A", 1600m, 800m), (section.SectionName, section.ToPay, section.Overdue));
    }

    [Fact]
    public async Task SR04_A_department_sees_and_exports_only_its_own_dues()
    {
        await _campus.ChargeAsync(Nusrat);
        Reach(false, Bba);
        Assert.Empty((await _service.GetDuesAsync(new DuesRequest(null, null, null, false), Token)).Students!.Items);
        Assert.Empty((await _service.GetDuesAsync(new DuesRequest(Cse, null, null, false), Token)).Students!.Items);
        await _service.ExportDuesAsync(new DuesRequest(Cse, null, null, false), ExportFormat.Csv, Token);
        Assert.Empty(_files[^1].Rows);

        Reach(false, Cse);
        await _service.ExportDuesAsync(new DuesRequest(null, null, null, false), ExportFormat.Csv, Token);
        Assert.Equal(Nusrat, Assert.Single(_files[^1].Rows)[0]);
        await _auditLog.Received(2).AddAsync(Arg.Is(UA.Entities.Administration.Enums.AuditAction.Exported), Arg.Is(ModuleCodes.Finance), Arg.Is(ReportCodes.Dues), Arg.Is((string?)null), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR04_Without_the_permission_there_is_no_report()
    {
        _campus.Allow();
        _campus.Access.RequireAsync(Permissions.DueView, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetCollectionAsync(null, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetDuesAsync(new DuesRequest(null, null, null, false), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetWaiversAsync(null, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ExportRefundsAsync(null, ExportFormat.Csv, Token));
        Assert.Null(await _service.FindSummaryAsync(Token)); // no Accountant, no box
    }
}

/// <summary>IMPORT-2 (FR-SEC-14, BR-39): what students still owe from before the system.</summary>
public class OpeningBalanceImportTests
{
    private readonly Campus _campus = new();
    private readonly List<Due> _dues = [];
    private readonly OpeningBalanceImport _import;

    public OpeningBalanceImportTests()
    {
        _campus.Saving = () =>
        {
            foreach (var due in _campus.Accounts.SelectMany(a => a.Dues))
            {
                due.LedgerAccount ??= _campus.Accounts.Single(a => a.Id == due.LedgerAccountId);
                due.ImportBatchId = due.ImportBatch?.Id;
                Track(_dues, due);
            }
        };
        _import = new OpeningBalanceImport(_campus.Accounts.AsRepository(), _dues.AsRepository(), _campus.Ledger);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ImportRow Row(int no, string id, string amount, string day = "2026-12-31", string text = "") => new(no,
        new Dictionary<string, string> { ["Student ID"] = id, ["Amount"] = amount, ["Due date"] = day, ["What it is for"] = text }, _import.Columns);

    private async Task ImportAsync(int batchId, params ImportRow[] rows)
    {
        var write = await _import.CheckAsync(rows, Token);
        Assert.All(rows, r => Assert.Empty(r.Problems));
        await write(new ImportBatch { Id = batchId });
        _campus.Save();
    }

    [Fact]
    public async Task IMPORT2_The_old_dues_come_into_the_ledger_and_stop_the_registration()
    {
        await _campus.OpenRegistrationAsync(Nusrat);
        var before = _campus.Balance(Nusrat);
        await ImportAsync(5, Row(2, Nusrat, "4500.50", text: "Semester fee of 2026, Semester 1"));

        var due = _dues.Single(d => d.ImportBatchId == 5);
        Assert.Equal((4500.50m, new DateOnly(2026, 12, 31), DueStatus.Open, "Opening balance: Semester fee of 2026, Semester 1"), (due.Amount, due.DueDate, due.Status, due.Description));
        Assert.Equal(4500.50m, _campus.Balance(Nusrat) - before);
        await _campus.Notifications.DidNotReceive().EnqueueAsync(Arg.Any<UserAccount>(), NotificationEventCodes.PaymentReceived, Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>(), null,
            Arg.Any<CancellationToken>());
        var group = Assert.Single(await _import.FindImportedAsync(5, Token));
        Assert.Equal(("BSc CSE, batch of 2026", 1, "Together ৳ 4,500.50"), (group.Name, group.Rows, group.Details));
    }

    [Theory]
    [InlineData("0", "2026-12-31")]
    [InlineData("-5", "2026-12-31")]
    [InlineData("10.005", "2026-12-31")]
    [InlineData("10000001", "2026-12-31")]
    [InlineData("", "2026-12-31")]
    [InlineData("100", "31-12-2026")]
    [InlineData("100", "")]
    public async Task IMPORT2_A_wrong_amount_or_day_is_reported(string amount, string day)
    {
        var row = Row(2, Nusrat, amount, day);
        await _import.CheckAsync([row], Token);
        Assert.Single(row.Problems);
    }

    [Fact]
    public async Task IMPORT2_Each_student_has_one_opening_balance()
    {
        ImportRow[] rows = [Row(2, Nusrat, "100"), Row(3, Nusrat, "200"), Row(4, "99999999", "300")];
        await _import.CheckAsync(rows, Token);
        Assert.Empty(rows[0].Problems);
        Assert.StartsWith("Row 2 has the same student.", Assert.Single(rows[1].Problems).Message);
        Assert.StartsWith("There is no student with this ID.", Assert.Single(rows[2].Problems).Message);

        await ImportAsync(5, Row(2, Nusrat, "100"));
        var again = Row(2, Nusrat, "100");
        await _import.CheckAsync([again], Token);
        Assert.StartsWith("This student has an opening balance already.", Assert.Single(again.Problems).Message);

        _dues.Single(d => d.ImportBatchId == 5).Status = DueStatus.Cancelled; // corrected by the Accountant, so it may come again
        await ImportAsync(6, Row(2, Nusrat, "80"));
    }
}
