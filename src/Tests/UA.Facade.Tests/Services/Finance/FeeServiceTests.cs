using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Finance;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Finance;

/// <summary>FR-FIN-01, FR-FIN-02, SR-03: a new amount is a new version with the approval of the Syndicate. And the reminder three days before a due date.</summary>
public class FeeServiceTests
{
    private const string Reference = "SYN-FEE-2027-0001";

    private readonly Campus _campus = new();
    private readonly FeeService _service;

    public FeeServiceTests()
    {
        _campus.Allow(Permissions.FeeRateView, Permissions.FeeRateManage);
        _campus.Approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "No."));
        _campus.Approvals.RequireAsync(Reference, ApprovalTypeCodes.FeeApproval, Cse, ApprovingBodyCodes.Syndicate, Arg.Any<CancellationToken>()).Returns(44);
        _service = new FeeService(_campus.FeeTypes.AsRepository(), _campus.FeeRates.AsRepository(), new List<Department> { _campus.Program.Department }.AsRepository(), _campus.Approvals, _campus.Access,
            _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private FeeType Type(string code) => _campus.FeeTypes.Single(t => t.Code == code);

    private Task SetAsync(string code, decimal amount, int year = 2027, int semesterNo = 2, string reference = Reference, string? courseType = null) =>
        _service.SetRateAsync(new SetFeeRateRequest(Type(code).Id, Cse, courseType, 2020, year, semesterNo, amount, reference), Token);

    [Fact]
    public async Task FRFIN02_A_new_amount_holds_from_its_semester_and_the_old_one_until_then()
    {
        await SetAsync(FeeTypeCodes.Semester, 7000);

        var added = _campus.FeeRates[^1];
        Assert.Equal((7000m, new DateOnly(2027, 7, 1), 44, true), (added.Amount, added.EffectiveFrom, added.ApprovalRecordId, added.IsCurrent));
        Assert.Equal(SemesterFee, await _campus.Ledger.FindPriceAsync(_campus.Batch, FeeTypeCodes.Semester, new(2027, 6, 30), Token));
        Assert.Equal(7000, await _campus.Ledger.FindPriceAsync(_campus.Batch, FeeTypeCodes.Semester, new(2027, 7, 1), Token));
    }

    [Fact]
    public async Task SR03_A_correction_before_the_start_replaces_the_version_and_keeps_it()
    {
        await SetAsync(FeeTypeCodes.Semester, 7000);
        await SetAsync(FeeTypeCodes.Semester, 7500);

        var rows = _campus.FeeRates.FindAll(r => r.EffectiveFrom == new DateOnly(2027, 7, 1));
        Assert.Equal([(7000m, 1, false), (7500m, 2, true)], rows.Select(r => (r.Amount, r.VersionNo, r.IsCurrent)));
        Assert.Equal(rows[0].Id, rows[1].SupersedesId);
    }

    [Fact]
    public async Task SR03_A_past_amount_changes_only_while_it_is_provisional()
    {
        await SetAsync(FeeTypeCodes.Semester, 6500, 2027, 1); // the seeded amount was provisional
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.Semester, 6600, 2027, 1));
        Assert.Equal(6500, await _campus.Ledger.FindPriceAsync(_campus.Batch, FeeTypeCodes.Semester, new(2027, 1, 1), Token));
    }

    [Fact]
    public async Task BR41_An_amount_needs_the_approval_and_a_valid_form()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.Semester, 7000, reference: "SYN-FEE-2027-9999"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.Semester, -1));
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.Semester, 1.005m));
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.Semester, 7000, semesterNo: 3));
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.Semester, 7000, courseType: "Theory")); // only the examination fee differs by type
        await Assert.ThrowsAsync<BusinessRuleException>(() => SetAsync(FeeTypeCodes.OpeningBalance, 7000));
        Assert.DoesNotContain(_campus.FeeRates, r => r.ApprovalRecordId is not null);
    }

    [Fact]
    public async Task SR04_Others_see_the_fees_and_set_none()
    {
        _campus.Allow(Permissions.FeeRateView);
        await Assert.ThrowsAsync<AccessDeniedException>(() => SetAsync(FeeTypeCodes.Semester, 7000));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SetDueDaysAsync(Type(FeeTypeCodes.LateFine).Id, "AQ==", 7, Token));

        var list = await _service.ListAsync(Cse, Token);
        Assert.False(list.CanChange);
        Assert.DoesNotContain(list.Fees, f => f.Code == FeeTypeCodes.OpeningBalance);
    }

    [Fact]
    public async Task FRFIN03_The_days_to_pay_change_only_where_the_calendar_does_not_give_the_date()
    {
        var fine = Type(FeeTypeCodes.LateFine);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SetDueDaysAsync(fine.Id, "AAAA", 7, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SetDueDaysAsync(fine.Id, "AQ==", 366, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SetDueDaysAsync(Type(FeeTypeCodes.Semester).Id, "AQ==", 7, Token));
        await _service.SetDueDaysAsync(fine.Id, "AQ==", 7, Token);
        Assert.Equal((short)7, fine.DueDays);
    }

    [Fact]
    public async Task FRFIN03_A_fee_without_an_amount_for_the_department_is_not_guessed()
    {
        _campus.FeeRates.RemoveAll(r => r.FeeType.Code == FeeTypeCodes.Retake);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _campus.ChargeAsync(Nusrat));
    }

    [Fact]
    public async Task FRFIN03_An_amount_of_0_makes_no_due()
    {
        _campus.FeeRates.Single(r => r.FeeType.Code == FeeTypeCodes.Retake).Amount = 0;
        Assert.Null(await _campus.Ledger.ChargeAsync(_campus.Account(Nusrat), new Charge(FeeTypeCodes.Retake, null, _campus.Clock.Today, "Retake"), null, Token));
        Assert.Empty(_campus.Entries);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 0)]
    [InlineData(-1, 0)]
    public async Task FRFIN09_A_student_is_reminded_three_days_before_the_due_date(int days, int messages)
    {
        await _campus.ChargeAsync(Nusrat, dueDate: _campus.Clock.Today.AddDays(days));
        var paid = await _campus.ChargeAsync(Rafid, dueDate: _campus.Clock.Today);
        await _campus.PayAsync(Rafid, RetakeFee, paid);
        List<Due> dues = [.. _campus.Accounts.SelectMany(a => a.Dues)];

        Assert.Equal(messages, await new DueReminderService(dues.AsRepository(), new List<Notification>().AsRepository(), _campus.Notifications, _campus.Clock, _campus.UnitOfWork).RemindAsync(Token));
    }
}
