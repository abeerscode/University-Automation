using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Tests.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Finance;

/// <summary>The migrated database matches docs/database/schema/05-fees-finance.md (FIN1).</summary>
[Collection("Audit log")]
public sealed class Fin1Tests(SqlServerFixture fixture) : CampusTests(fixture)
{
    [Fact]
    public async Task BR37_Every_fee_has_a_provisional_amount_and_the_opening_balance_none()
    {
        var types = await Context.Set<FeeType>().AsNoTracking().Include(t => t.Rates).ToListAsync(Token);

        Assert.Equal(16, types.Count);
        Assert.All(types.SelectMany(t => t.Rates), r => Assert.True(r.IsProvisional && r.Amount > 0));
        Assert.Empty(types.Single(t => t.Code == FeeTypeCodes.OpeningBalance).Rates);
        Assert.Equal([1, 2, 3, 4], types.Single(t => t.Code == FeeTypeCodes.Semester).Rates.Select(r => r.DepartmentId ?? 0).Order());
    }

    [Fact]
    public async Task BR40_Only_the_Accountant_returns_money_and_records_free_studentships()
    {
        foreach (var permission in new[] { Permissions.RefundManage, Permissions.WaiverManage, Permissions.PaymentReverse, Permissions.BankDepositRecord })
            Assert.Equal([Roles.Accountant], await AllowedRolesAsync(permission));
    }

    [Fact]
    public async Task SR03_A_rate_starts_with_a_semester_and_needs_an_approval_or_is_provisional()
    {
        await AssertRefusedAsync("CK_FeeRate_EffectiveFrom", Rate(new DateOnly(2027, 2, 1)));
        var final = Rate(new DateOnly(2027, 7, 1));
        final.IsProvisional = false;
        await AssertRefusedAsync("CK_FeeRate_Approval", final);
        await SaveAsync(Rate(new DateOnly(2027, 7, 1)));
        await AssertRefusedAsync("UX_FeeRate_Current", Rate(new DateOnly(2027, 7, 1)));

        FeeRate Rate(DateOnly from) => new() { FeeTypeId = 3, DepartmentId = Cse, FromAdmissionYear = 2000, EffectiveFrom = from, Amount = 2500, IsProvisional = true, VersionNo = 1 };
    }

    [Fact]
    public async Task BR39_Money_comes_online_or_with_a_bank_slip_that_is_used_once()
    {
        await SaveAsync(Slip("SL-1"));

        await AssertRefusedAsync("UX_Payment_BankSlipNumber", Slip("SL-1"));
        await AssertRefusedAsync("CK_Payment_Source", Slip(null));
        var online = Slip("SL-2");
        online.Channel = PaymentChannel.Online;
        await AssertRefusedAsync("CK_Payment_Source", online);
        var nothing = Slip("SL-3");
        nothing.Amount = 0;
        await AssertRefusedAsync("CK_Payment_Amount", nothing);
    }

    [Fact]
    public async Task NFRINT02_A_transaction_of_the_gateway_is_recorded_once_with_the_right_amount()
    {
        await SaveAsync(Attempt("O-1", "T-1", 500));

        await AssertRefusedAsync("UX_GatewayPayment_Gateway_TransactionId", Attempt("O-2", "T-1", 500));
        await AssertRefusedAsync("UX_GatewayPayment_OrderNo", Attempt("O-1", "T-2", 500));
        await AssertRefusedAsync("CK_GatewayPayment_Match", Attempt("O-3", "T-3", 499));
        await AssertRefusedAsync("CK_GatewayPayment_Successful", Attempt("O-4", null, 500));

        GatewayPayment Attempt(string order, string? transaction, decimal received) => new()
        {
            LedgerAccountId = Account.Id, OrderNo = order, TransactionId = transaction, Amount = 500, ReceivedAmount = received, CompletedAt = Clock.Now, Status = GatewayPaymentStatus.Successful
        };
    }

    [Fact]
    public async Task BR40_A_student_has_one_free_studentship_per_semester()
    {
        var approval = await NewApprovalAsync(1);
        var first = Waiver(approval);
        await SaveAsync(first);

        await AssertRefusedAsync("UX_Waiver_LedgerAccountId_AcademicTermId", Waiver(approval));
        await AssertChangeRefusedAsync<Waiver>("CK_Waiver_Applied", first.Id, w => w.Amount = 1000);
        await AssertChangeRefusedAsync<Waiver>("CK_Waiver_Revoked", first.Id, w => w.RevokedAt = Clock.Now);

        Waiver Waiver(int approvalId) => new() { LedgerAccountId = Account.Id, AcademicTermId = Term.Id, Share = WaiverShare.Half, ApprovalRecordId = approvalId };
    }

    [Fact]
    public async Task FRFIN11_A_line_of_the_ledger_has_its_sign_and_its_source()
    {
        var due = await NewDueAsync();

        await AssertRefusedAsync("CK_LedgerEntry_Sign", Line(due, -2000));
        var withoutSource = Line(due, 2000);
        withoutSource.DueId = null;
        await AssertRefusedAsync("CK_LedgerEntry_Source", withoutSource);
        await SaveAsync(Line(due, 2000));
        await AssertRefusedAsync("UX_LedgerEntry_DueId_EntryType", Line(due, 2000));
        var cancellation = Line(due, -2000);
        cancellation.EntryType = LedgerEntryType.DueCancellation;
        await AssertRefusedAsync("CK_LedgerEntry_Reverses", cancellation); // it says what it takes back, and why
    }

    [Fact]
    public async Task BR42_A_line_of_the_ledger_is_never_changed()
    {
        var line = Line(await NewDueAsync(), 2000);
        await SaveAsync(line);

        await Assert.ThrowsAsync<SqlException>(() => Context.Database.ExecuteSqlAsync($"UPDATE fin.LedgerEntry SET Amount = 1 WHERE Id = {line.Id}", Token));
    }

    [Fact]
    public async Task BR42_A_line_of_the_ledger_is_never_deleted()
    {
        var line = Line(await NewDueAsync(), 2000);
        await SaveAsync(line);

        await Assert.ThrowsAsync<SqlException>(() => Context.Database.ExecuteSqlAsync($"DELETE fin.LedgerEntry WHERE Id = {line.Id}", Token));
    }

    [Fact]
    public async Task BR39_A_payment_pays_a_due_of_its_own_ledger_once()
    {
        var due = await NewDueAsync();
        var payment = Slip("SL-9");
        await SaveAsync(payment);
        await SaveAsync(Allocation());

        await AssertRefusedAsync("UX_PaymentAllocation_PaymentId_DueId", Allocation());
        var foreign = Allocation();
        (foreign.LedgerAccountId, foreign.ReleasedAt, foreign.ReleaseReason) = (Account.Id + 1000, Clock.Now, "Test");
        await AssertRefusedAsync("FK_PaymentAllocation", foreign);

        PaymentAllocation Allocation() => new() { PaymentId = payment.Id, DueId = due, LedgerAccountId = Account.Id, Amount = 2000 };
    }

    [Fact]
    public async Task BR40_A_refund_has_its_transfer_when_it_is_made()
    {
        var payment = Slip("SL-10");
        await SaveAsync(payment);
        var refund = new Refund
        {
            PaymentId = payment.Id, LedgerAccountId = Account.Id, Amount = 500, Reason = "Paid twice", Method = RefundMethod.BankTransfer, AccountReference = "Sonali Bank",
            ApprovalRecordId = await NewApprovalAsync(2), Status = RefundStatus.RefundPending
        };
        await SaveAsync(refund);

        await AssertChangeRefusedAsync<Refund>("CK_Refund_Refunded", refund.Id, r => r.Status = RefundStatus.Refunded);
        await AssertChangeRefusedAsync<Refund>("CK_Refund_Cancelled", refund.Id, r => r.Status = RefundStatus.Cancelled);
    }

    private Payment Slip(string? number) => new() { LedgerAccountId = Account.Id, Channel = PaymentChannel.BankBooth, BankSlipNumber = number, Amount = 5000, PaidOn = Clock.Today };

    private LedgerEntry Line(int dueId, decimal amount) => new() { LedgerAccountId = Account.Id, EntryType = LedgerEntryType.Due, EntryDate = Clock.Today, Amount = amount, DueId = dueId };

    private async Task<int> NewDueAsync()
    {
        var semesterFee = await Context.Set<FeeType>().Where(t => t.Code == FeeTypeCodes.Semester).Select(t => t.Id).SingleAsync(Token);
        var due = new Due { LedgerAccountId = Account.Id, FeeTypeId = semesterFee, AcademicTermId = Term.Id, Description = "Semester fee", Amount = 2000, DueDate = Clock.Today };
        await SaveAsync(due);
        return due.Id;
    }
}
