using NSubstitute;
using UA.Entities.Academics.Enums;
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

/// <summary>Bank slips, credits and reversals (FR-FIN-06 to FR-FIN-08, FR-FIN-11, BR-39, BR-42).</summary>
public class LedgerServiceTests
{
    private readonly Campus _campus = new();
    private readonly LedgerService _service;

    public LedgerServiceTests()
    {
        _campus.Allow(Permissions.LedgerView, Permissions.BankDepositRecord, Permissions.PaymentReverse);
        _service = new LedgerService(_campus.Accounts.AsRepository(), _campus.Payments.AsRepository(), _campus.View, _campus.Ledger, _campus.Registration, _campus.Access, _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<DepositResultDto> DepositAsync(decimal amount, string slip, params Due[] dues) =>
        _service.RecordDepositAsync(new BankDepositRequest(Nusrat, _campus.Version(Nusrat), slip, amount, _campus.Clock.Today, [.. dues.Select(d => d.Id)]), Token);

    [Fact]
    public async Task FRFIN06_A_bank_slip_settles_the_dues_and_gives_a_receipt()
    {
        var (first, second) = (await _campus.ChargeAsync(Nusrat), await _campus.ChargeAsync(Nusrat));

        var result = await DepositAsync(2 * RetakeFee + 50, " BB-1 ", first, second);

        Assert.Equal(new DepositResultDto("R-2027-000001", 50, 0), result);
        Assert.Equal((DueStatus.Settled, DueStatus.Settled), (first.Status, second.Status));
        Assert.Equal(-50, _campus.Balance(Nusrat));
        var receipt = Assert.Single(_campus.Receipts);
        Assert.Equal([RetakeFee, RetakeFee, 50m], receipt.Lines.Select(l => l.Amount));
        Assert.Equal("BB-1", Assert.Single(_campus.Payments).BankSlipNumber);
        await _campus.Notifications.Received(1).EnqueueAsync(_campus.Student(Nusrat).UserAccount, NotificationEventCodes.PaymentReceived, "Payment:R-2027-000001",
            Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BR39_Money_that_does_not_cover_a_due_stays_a_credit_and_the_due_stays_open()
    {
        var due = await _campus.ChargeAsync(Nusrat);

        var result = await DepositAsync(RetakeFee - 1, "BB-1", due);

        Assert.Equal((RetakeFee - 1, 1), (result.Credit, result.StillOpen));
        Assert.Equal(DueStatus.Open, due.Status);
        Assert.Equal(1, _campus.Balance(Nusrat));
    }

    [Fact]
    public async Task FRFIN07_Receipt_numbers_go_on_within_the_year()
    {
        await DepositAsync(100, "BB-1");
        await DepositAsync(100, "BB-2");
        _campus.Clock.Now = At(2028, 1, 2);
        await DepositAsync(100, "BB-3");

        Assert.Equal(["R-2027-000001", "R-2027-000002", "R-2028-000001"], _campus.Receipts.Select(r => r.ReceiptNo));
    }

    [Fact]
    public async Task FRFIN06_The_same_slip_is_recorded_once_until_it_is_reversed()
    {
        await DepositAsync(100, "BB-1");

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => DepositAsync(100, " BB-1"));
        Assert.Contains(Nusrat, error.Message, StringComparison.Ordinal);

        await _service.ReverseAsync(new ReversePaymentRequest(Nusrat, _campus.Version(Nusrat), _campus.Payments[0].Id, "Wrong amount", null), Token);
        await DepositAsync(120, "BB-1");
        Assert.Equal(-120, _campus.Balance(Nusrat));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10.005)]
    public async Task FRFIN06_An_amount_is_positive_with_two_decimals(double amount)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => DepositAsync((decimal)amount, "BB-1"));
        Assert.Empty(_campus.Entries);
    }

    [Fact]
    public async Task FRFIN06_A_slip_of_tomorrow_and_a_settled_due_are_refused()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordDepositAsync(
            new BankDepositRequest(Nusrat, _campus.Version(Nusrat), "BB-1", 800, _campus.Clock.Today.AddDays(1), [due.Id]), Token));
        await DepositAsync(RetakeFee, "BB-1", due);

        await Assert.ThrowsAsync<BusinessRuleException>(() => DepositAsync(RetakeFee, "BB-2", due));
    }

    [Fact]
    public async Task FRFIN06_The_due_of_another_student_is_refused()
    {
        var other = await _campus.ChargeAsync(Rafid);

        await Assert.ThrowsAsync<BusinessRuleException>(() => DepositAsync(RetakeFee, "BB-1", other));
        Assert.Equal(DueStatus.Open, other.Status);
    }

    [Fact]
    public async Task SR12_A_ledger_that_changed_in_the_meantime_is_not_changed()
    {
        var old = _campus.Version(Nusrat);
        _campus.Account(Nusrat).RowVersion = [8];

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.RecordDepositAsync(new BankDepositRequest(Nusrat, old, "BB-1", 100, _campus.Clock.Today, []), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.UseCreditAsync(Nusrat, old, 1, 1, Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.ReverseAsync(new ReversePaymentRequest(Nusrat, old, 1, "x", null), Token));
    }

    [Fact]
    public async Task SR04_Each_step_needs_its_own_permission()
    {
        _campus.Allow(Permissions.LedgerView);

        await Assert.ThrowsAsync<AccessDeniedException>(() => DepositAsync(100, "BB-1"));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.UseCreditAsync(Nusrat, "", 1, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ReverseAsync(new ReversePaymentRequest(Nusrat, "", 1, "x", null), Token));
        Assert.Equal(LedgerRightsDto.None, (await _service.GetAsync(Nusrat, Token)).Rights);
        _campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(Nusrat, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetReceiptAsync(1, Token));
    }

    [Fact]
    public async Task FRFIN08_A_credit_pays_a_later_due_that_it_covers_in_full()
    {
        await DepositAsync(RetakeFee, "BB-1");
        var due = await _campus.ChargeAsync(Nusrat);
        var second = await _campus.ChargeAsync(Nusrat);
        var payment = _campus.Payments[0];

        await _service.UseCreditAsync(Nusrat, _campus.Version(Nusrat), payment.Id, due.Id, Token);

        Assert.Equal((DueStatus.Settled, DueStatus.Open), (due.Status, second.Status));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UseCreditAsync(Nusrat, _campus.Version(Nusrat), payment.Id, second.Id, Token)); // nothing is left
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UseCreditAsync(Nusrat, _campus.Version(Nusrat), payment.Id, due.Id, Token)); // paid already
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UseCreditAsync(Nusrat, _campus.Version(Nusrat), 1, second.Id, Token));
    }

    [Fact]
    public async Task FRFIN11_A_reversal_opens_the_due_again_and_keeps_both_lines()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        await DepositAsync(RetakeFee, "BB-1", due);
        var payment = _campus.Payments[0];

        await _service.ReverseAsync(new ReversePaymentRequest(Nusrat, _campus.Version(Nusrat), payment.Id, " Slip of another student ", null), Token);

        Assert.Equal((DueStatus.Open, "Slip of another student"), (due.Status, payment.ReversalReason));
        Assert.Equal(RetakeFee, _campus.Balance(Nusrat));
        Assert.Equal([LedgerEntryType.Due, LedgerEntryType.Payment, LedgerEntryType.PaymentReversal], _campus.Entries.Select(e => e.EntryType)); // BR-42
        Assert.Same(_campus.Entries[1], _campus.Entries[2].Reverses);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ReverseAsync(new ReversePaymentRequest(Nusrat, _campus.Version(Nusrat), payment.Id, "Again", null), Token));
    }

    [Fact]
    public async Task FRFIN11_A_reversal_after_the_due_date_needs_a_new_one_and_a_reason()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        await DepositAsync(RetakeFee, "BB-1", due);
        var payment = _campus.Payments[0];
        _campus.Clock.Now = At(2027, 2, 20);

        Task ReverseAsync(string reason, DateOnly? date) => _service.ReverseAsync(new ReversePaymentRequest(Nusrat, _campus.Version(Nusrat), payment.Id, reason, date), Token);
        await Assert.ThrowsAsync<BusinessRuleException>(() => ReverseAsync(" ", new(2027, 3, 1)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => ReverseAsync("Wrong", new(2027, 2, 19)));
        Assert.Null(payment.ReversedAt);
    }

    [Fact]
    public async Task FRACA08_The_deposit_that_settles_the_semester_fee_confirms_the_registration()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        var term = (await _campus.Registration.FindTermAsync(Token))!;
        await _campus.Registration.SubmitAsync(registration, _campus.Account(Nusrat), term, Token);
        Assert.Equal(RegistrationStatus.Submitted, registration.Status);

        await DepositAsync(SemesterFee, "BB-1", registration.SemesterFeeDue!);

        Assert.Equal(RegistrationStatus.Confirmed, registration.Status);
    }

    [Fact]
    public async Task FRFIN08_The_ledger_shows_open_dues_payments_and_the_balance_after_each_line()
    {
        var late = await _campus.ChargeAsync(Nusrat, dueDate: new DateOnly(2027, 1, 4));
        await _campus.ChargeAsync(Nusrat, FeeTypeCodes.LateFine);
        await DepositAsync(RetakeFee, "BB-1");
        _campus.Clock.Now = At(2027, 1, 5);

        var ledger = await _service.GetAsync(Nusrat, Token);

        Assert.Equal((LateFine, RetakeFee, RetakeFee), (ledger.Balance, ledger.Overdue, ledger.Credit));
        Assert.Equal(late.Id, ledger.OpenDues[0].Id);
        Assert.Equal([LateFine, RetakeFee + LateFine, RetakeFee], ledger.Lines.Select(l => l.Balance)); // the newest line first
        Assert.True(ledger.Rights.MayRecordDeposit);
        Assert.False(ledger.Rights.MayRefund);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync("99999999", Token));
    }

    [Fact]
    public async Task FRFIN08_The_list_finds_a_student_by_name_and_those_with_a_credit()
    {
        var due = await _campus.ChargeAsync(Rafid);
        await _campus.PayAsync(Rafid, RetakeFee, due);
        await DepositAsync(100, "BB-1");

        Assert.Equal(Nusrat, Assert.Single((await _service.SearchAsync(new LedgerSearchRequest(null, null, OnlyWithCredit: true, 1), Token)).Items).StudentId);
        Assert.Equal(Rafid, Assert.Single((await _service.SearchAsync(new LedgerSearchRequest(" Rafid ", null, false, 1), Token)).Items).StudentId);
        Assert.Empty((await _service.SearchAsync(new LedgerSearchRequest(null, Bba, false, 1), Token)).Items);
    }
}
