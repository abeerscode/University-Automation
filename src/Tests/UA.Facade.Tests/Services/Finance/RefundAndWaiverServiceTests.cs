using NSubstitute;
using NSubstitute.ExceptionExtensions;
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

/// <summary>FR-FIN-12, FR-FIN-15, BR-40, BR-41: money goes back and fees are reduced on an approval only.</summary>
public class RefundAndWaiverServiceTests
{
    private const string Reference = "CSE-REF-2027-0001";

    private readonly Campus _campus = new();
    private readonly RefundService _refunds;
    private readonly WaiverService _waivers;

    public RefundAndWaiverServiceTests()
    {
        _campus.Allow(Permissions.RefundManage, Permissions.WaiverManage);
        _campus.Approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new BusinessRuleException("BR-41", "There is no such approval."));
        foreach (var type in new[] { ApprovalTypeCodes.Refund, ApprovalTypeCodes.FreeStudentship })
            _campus.Approvals.RequireAsync(Reference, type, Cse, null, Arg.Any<CancellationToken>()).Returns(31);
        _refunds = new RefundService(_campus.Refunds.AsRepository(), _campus.Receipts.AsRepository(), _campus.Registrations.AsRepository(), _campus.Ledger, _campus.Approvals, _campus.Access,
            _campus.Clock, _campus.UnitOfWork);
        _waivers = new WaiverService(_campus.Waivers.AsRepository(), _campus.Terms.AsRepository(), _campus.Ledger, _campus.Registration, _campus.Approvals, _campus.Access, _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task RefundAsync(Payment payment, decimal amount, int? cancelDue = null, string reference = Reference) => _refunds.RecordAsync(
        new RefundRequest(Nusrat, _campus.Version(Nusrat), payment.Id, cancelDue, amount, "Paid twice", "BankTransfer", "Invented 1", reference), Token);

    private Task WaiveAsync(string share, int? termId = null, string reference = Reference) =>
        _waivers.RecordAsync(new WaiverRequest(Nusrat, _campus.Version(Nusrat), termId ?? _campus.Term.Id, share, reference), Token);

    private Task RevokeAsync(string reason = "The result was corrected", DateOnly? newDueDate = null) =>
        _waivers.RevokeAsync(new RevokeWaiverRequest(Nusrat, _campus.Version(Nusrat), _campus.Waivers.Single(w => w.RevokedAt is null).Id, reason, null, newDueDate), Token);

    [Fact]
    public async Task BR40_A_refund_takes_no_more_than_the_credit_of_the_payment()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var payment = await _campus.PayAsync(Nusrat, RetakeFee + 200, due);

        await Assert.ThrowsAsync<BusinessRuleException>(() => RefundAsync(payment, 200.01m));
        await RefundAsync(payment, 200);

        Assert.Equal(0, _campus.Balance(Nusrat));
        Assert.Equal(RefundStatus.RefundPending, Assert.Single(_campus.Refunds).Status);
        await Assert.ThrowsAsync<BusinessRuleException>(() => RefundAsync(payment, 1)); // the pending one uses the credit
    }

    [Fact]
    public async Task BR41_A_refund_needs_its_approval()
    {
        var payment = await _campus.PayAsync(Nusrat, 500);

        await Assert.ThrowsAsync<BusinessRuleException>(() => RefundAsync(payment, 500, reference: "CSE-REF-2027-9999"));

        Assert.Empty(payment.Refunds);
        Assert.Equal(-500, _campus.Balance(Nusrat));
    }

    [Fact]
    public async Task FRFIN12_A_refund_can_cancel_the_paid_due_in_the_same_step()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var payment = await _campus.PayAsync(Nusrat, RetakeFee, due);

        await RefundAsync(payment, RetakeFee, due.Id);

        Assert.Equal((DueStatus.Cancelled, 0m), (due.Status, _campus.Balance(Nusrat)));
        Assert.All(due.Allocations, a => Assert.NotNull(a.ReleasedAt));
    }

    [Fact]
    public async Task FRFIN12_The_fee_of_a_registration_that_holds_is_not_returned()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        var payment = await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);

        await Assert.ThrowsAsync<BusinessRuleException>(() => RefundAsync(payment, SemesterFee, registration.SemesterFeeDueId));
        Assert.Equal(DueStatus.Settled, registration.SemesterFeeDue!.Status);
    }

    [Fact]
    public async Task FRFIN12_A_refund_is_finished_once_with_the_transfer_or_cancelled_with_a_reason()
    {
        var payment = await _campus.PayAsync(Nusrat, 500);
        await RefundAsync(payment, 300);
        await RefundAsync(payment, 200);
        var (done, dropped) = (_campus.Refunds[0], _campus.Refunds[1]);
        done.CreatedAt = dropped.CreatedAt = _campus.Clock.Now;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _refunds.CompleteAsync(done.Id, " ", _campus.Clock.Today, Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _refunds.CompleteAsync(done.Id, "TR-1", _campus.Clock.Today.AddDays(1), Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _refunds.CompleteAsync(done.Id, "TR-1", _campus.Clock.Today.AddDays(-1), Token));
        await _refunds.CompleteAsync(done.Id, "TR-1", _campus.Clock.Today, Token);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _refunds.CancelAsync(done.Id, "Late", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _refunds.CancelAsync(dropped.Id, "", Token));
        await _refunds.CancelAsync(dropped.Id, "The account is closed", Token);

        Assert.Equal((RefundStatus.Refunded, RefundStatus.Cancelled), (done.Status, dropped.Status));
        Assert.Equal(-200, _campus.Balance(Nusrat)); // a credit again
        await Assert.ThrowsAsync<NotFoundException>(() => _refunds.CancelAsync(1, "x", Token));
    }

    [Fact]
    public async Task SR04_Only_the_Accountant_returns_money_and_records_a_free_studentship()
    {
        _campus.Allow(Permissions.LedgerView);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _refunds.ListAsync(null, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => RefundAsync(new Payment(), 1));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _refunds.CompleteAsync(1, "x", _campus.Clock.Today, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => WaiveAsync("Full"));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _waivers.RevokeAsync(new RevokeWaiverRequest(Nusrat, "", 1, "x", null, null), Token));
    }

    [Fact]
    public async Task BR40_A_free_studentship_that_came_first_reduces_the_fee_when_it_is_charged()
    {
        await WaiveAsync("Half");
        var registration = await _campus.OpenRegistrationAsync(Nusrat);

        Assert.Equal((SemesterFee, SemesterFee / 2), (registration.SemesterFeeDue!.Amount, _campus.Balance(Nusrat)));
        Assert.Equal(registration.SemesterFeeDueId, Assert.Single(_campus.Waivers).DueId);
    }

    [Fact]
    public async Task BR40_A_full_free_studentship_settles_the_open_fee()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);

        await WaiveAsync("Full");

        Assert.Equal((DueStatus.Settled, 0m), (registration.SemesterFeeDue!.Status, _campus.Balance(Nusrat)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => WaiveAsync("Half")); // one for a semester
    }

    [Fact]
    public async Task BR40_After_the_payment_the_reduction_becomes_a_credit()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);

        await WaiveAsync("Half");

        var fee = registration.SemesterFeeDue!;
        Assert.Equal((DueStatus.Settled, -SemesterFee / 2), (fee.Status, _campus.Balance(Nusrat)));
        Assert.Equal(SemesterFee / 2, Assert.Single(fee.Allocations, a => a.ReleasedAt is null).Amount);
        await RefundAsync(_campus.Payments[0], SemesterFee / 2);
        Assert.Equal(0, _campus.Balance(Nusrat));
    }

    [Fact]
    public async Task FRFIN15_Taking_it_back_makes_the_fee_open_again()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        await WaiveAsync("Full");
        await Assert.ThrowsAsync<BusinessRuleException>(() => RevokeAsync(" "));
        _campus.Clock.Now = At(2027, 1, 12);
        await RevokeAsync();

        Assert.Equal((DueStatus.Open, SemesterFee), (registration.SemesterFeeDue!.Status, _campus.Balance(Nusrat)));
        Assert.Equal([LedgerEntryType.Due, LedgerEntryType.Waiver, LedgerEntryType.WaiverReversal], _campus.Entries.Select(e => e.EntryType).Distinct());
    }

    [Fact]
    public async Task FRFIN15_After_the_due_date_taking_it_back_needs_a_new_date()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        await WaiveAsync("Full");
        _campus.Clock.Now = At(2027, 2, 1);

        await RevokeAsync(newDueDate: new DateOnly(2027, 2, 10));

        Assert.Equal((DueStatus.Open, new DateOnly(2027, 2, 10)), (registration.SemesterFeeDue!.Status, registration.SemesterFeeDue.DueDate));
        registration.SemesterFeeDue.DueDate = new DateOnly(2027, 1, 15);
        Assert.Throws<BusinessRuleException>(() => _campus.Ledger.Reopen(registration.SemesterFeeDue, null));
    }

    [Fact]
    public async Task BR40_A_payment_pays_the_whole_fee_again_after_the_free_studentship_ended()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        var payment = await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);
        await WaiveAsync("Half");
        await RevokeAsync();
        var fee = registration.SemesterFeeDue!;
        Assert.Equal(DueStatus.Open, fee.Status);

        _campus.Ledger.UseCredit(_campus.Account(Nusrat), payment, fee);
        _campus.Save();
        Assert.True(_campus.Ledger.Finish());
        _campus.Save();

        Assert.Equal((DueStatus.Settled, 0m), (fee.Status, _campus.Balance(Nusrat)));
        Assert.Equal(SemesterFee, Assert.Single(fee.Allocations, a => a.ReleasedAt is null).Amount);
    }

    [Fact]
    public async Task FRFIN15_A_free_studentship_is_for_the_present_semester_or_a_later_one_and_needs_the_approval()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => WaiveAsync("Full", _campus.PastTerm.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() => WaiveAsync("Quarter"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => WaiveAsync("Full", reference: "CSE-FRE-2027-9999"));
        Assert.Empty(_campus.Waivers);
        Assert.Equal(_campus.Term.Id, Assert.Single(await _waivers.GetTermsAsync(Token)).TermId);
    }

    [Fact]
    public async Task SR12_A_ledger_that_changed_in_the_meantime_is_not_changed()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _waivers.RecordAsync(new WaiverRequest(Nusrat, "AAAA", _campus.Term.Id, "Full", Reference), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _refunds.RecordAsync(new RefundRequest(Nusrat, "AAAA", 1, null, 1, "x", "Cheque", "y", Reference), Token));
    }
}
