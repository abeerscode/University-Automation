using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>Reads a ledger for the Accountant and for its owner in the same way. The caller has checked who may see it.</summary>
internal sealed class LedgerView(
    IRepository<LedgerAccount> accounts, IRepository<Receipt> receipts, IRepository<Waiver> waivers, IRepository<Refund> refunds, IRepository<Registration> registrations,
    IDocumentWriter writer, IClock clock)
{
    public async Task<LedgerDto?> FindAsync(string studentId, LedgerRightsDto rights, CancellationToken cancellationToken)
    {
        var account = await LedgerBook.Whole(accounts.Query()).AsNoTrackingWithIdentityResolution().SingleOrDefaultAsync(a => a.StudentId == studentId, cancellationToken);
        if (account is null)
            return null;
        var today = clock.Today;
        var ofAccount = account.Id;
        var numbers = await receipts.Query().Where(r => r.Payment.LedgerAccountId == ofAccount).ToDictionaryAsync(r => r.PaymentId, r => r.ReceiptNo, cancellationToken);
        var transactions = await accounts.Query().Where(a => a.Id == ofAccount).SelectMany(a => a.Payments).Where(p => p.GatewayPaymentId != null)
            .Select(p => new { p.Id, p.GatewayPayment!.TransactionId }).ToDictionaryAsync(p => p.Id, p => p.TransactionId, cancellationToken);
        var waived = await waivers.Query().AsNoTracking().Include(w => w.AcademicTerm).Include(w => w.ApprovalRecord).Where(w => w.LedgerAccountId == ofAccount)
            .OrderByDescending(w => w.Id).ToListAsync(cancellationToken);
        var returned = await refunds.Query().AsNoTracking().Include(r => r.ApprovalRecord).Where(r => r.LedgerAccountId == ofAccount).OrderByDescending(r => r.Id).ToListAsync(cancellationToken);
        var registered = await registrations.Query().Where(r => r.StudentId == studentId && r.SemesterFeeDueId != null && r.CancelledAt == null)
            .Select(r => r.SemesterFeeDueId!.Value).ToListAsync(cancellationToken);

        var student = account.Student!;
        var dues = account.Dues.ToDictionary(d => d.Id);
        List<DueDto> open = [.. account.Dues.Where(d => d.Status == DueStatus.Open).OrderBy(d => d.DueDate).ThenBy(d => d.Id).Select(d => ToDto(d, today))];
        List<PaymentDto> payments = [.. account.Payments.OrderByDescending(p => p.Id).Select(p => new PaymentDto(
            p.Id, numbers.GetValueOrDefault(p.Id, ""), p.Channel.ToString(), p.BankSlipNumber ?? transactions.GetValueOrDefault(p.Id), p.Amount, p.PaidOn,
            [.. p.Allocations.Where(a => a.ReleasedAt is null).Select(a => new PaidDueDto(a.DueId, dues[a.DueId].Description, a.Amount, dues[a.DueId].DueDate, !registered.Contains(a.DueId)))],
            PaymentRule.Credit(p), p.ReversedAt, p.ReversalReason, rights.MayReverse && PaymentRule.FindReversalProblem(p) is null))];
        return new LedgerDto(account.Id, student.StudentId, student.NameEnglish, student.Section.Batch.Program.Code, student.Section.Batch.AdmissionYear, student.Section.Name,
            student.Status.ToString(), account.Entries.Sum(e => e.Amount), open.Where(d => d.IsOverdue).Sum(d => d.ToPay), open, payments,
            [.. waived.Select(w => new WaiverDto(w.Id, TermText(w.AcademicTerm)!, w.Share.ToString(), w.Amount, w.ApprovalRecord.ReferenceNo, w.RevokedAt, w.RevocationReason))],
            [.. returned.Select(r => ToDto(r, student.StudentId, student.NameEnglish, numbers.GetValueOrDefault(r.PaymentId, ""), rights.MayRefund))],
            LinesOf(account, numbers, waived, returned), rights, Convert.ToBase64String(account.RowVersion));
    }

    /// <summary>FR-FIN-07: the receipt is made anew from what was stored, so a later reprint says the same.</summary>
    /// <param name="ownerUserId">Only a payment of this person; null for the Accountant.</param>
    public async Task<FileDownload> PrintReceiptAsync(int paymentId, int? ownerUserId, CancellationToken cancellationToken)
    {
        var receipt = await receipts.Query().AsNoTracking().Include(r => r.Lines).Include(r => r.Payment).ThenInclude(p => p.GatewayPayment)
            .SingleOrDefaultAsync(r => r.PaymentId == paymentId && (ownerUserId == null || r.Payment.LedgerAccount.Student!.UserAccountId == ownerUserId), cancellationToken)
            ?? throw new NotFoundException("This receipt does not exist. Open the ledger again and choose a payment.");
        var payment = receipt.Payment;
        return writer.Write(new PrintedDocument("Payment receipt", receipt.ReceiptNo, $"receipt-{receipt.ReceiptNo}", payment.ReversedAt is null ? null : "VOID",
            [
                new("Name", receipt.PayerName), new("Student ID", receipt.PayerReference), new("Paid on", DateText.Show(payment.PaidOn)),
                new("Paid", payment.Channel == PaymentChannel.Online ? "Online" : "At the bank booth of the university"),
                new(payment.Channel == PaymentChannel.Online ? "Transaction ID" : "Bank slip number", payment.BankSlipNumber ?? payment.GatewayPayment?.TransactionId ?? "")
            ],
            new DocumentTable(["Paid for", "Amount"], [.. receipt.Lines.OrderBy(l => l.LineNo).Select(l => (IReadOnlyList<string>)[l.Description, Money(l.Amount)])], [1]),
            new DocumentFact("Total", Money(receipt.Lines.Sum(l => l.Amount))),
            payment.ReversedAt is null ? ["This receipt was made by the University Automation System and needs no signature."]
                : [$"This payment was reversed on {DateText.Show(DateOnly.FromDateTime(payment.ReversedAt.Value.DateTime))}. The receipt is void."]));
    }

    public static RefundDto ToDto(Refund refund, string studentId, string name, string receiptNo, bool withAccount) => new(
        refund.Id, studentId, name, receiptNo, refund.Amount, refund.Reason, refund.Method.ToString(), withAccount ? refund.AccountReference : null,
        refund.ApprovalRecord.ReferenceNo, refund.Status.ToString(), refund.TransferReference, refund.RefundedOn, refund.CancellationReason, refund.CreatedAt);

    /// <param name="due">With its term, waivers and allocations.</param>
    public static DueDto ToDto(Due due, DateOnly today) => new(
        due.Id, due.Description, TermText(due.AcademicTerm), due.Amount, DueRule.Waived(due), DueRule.ToPay(due), due.DueDate, DueRule.IsOverdue(due.Status, due.DueDate, today));

    public static string? TermText(AcademicTerm? term) =>
        term is null ? null : string.Create(CultureInfo.InvariantCulture, $"{term.CalendarYear}, Semester {term.SemesterNo}");

    private static List<LedgerLineDto> LinesOf(LedgerAccount account, Dictionary<int, string> numbers, List<Waiver> waived, List<Refund> returned)
    {
        var balance = 0m;
        List<LedgerLineDto> lines = [];
        foreach (var entry in account.Entries.OrderBy(e => e.Id))
        {
            balance += entry.Amount;
            var text = entry.EntryType switch
            {
                LedgerEntryType.Due or LedgerEntryType.DueCancellation => account.Dues.Single(d => d.Id == entry.DueId).Description,
                LedgerEntryType.Payment or LedgerEntryType.PaymentReversal => $"Receipt {numbers.GetValueOrDefault(entry.PaymentId!.Value)}",
                LedgerEntryType.Waiver or LedgerEntryType.WaiverReversal => $"Semester fee, {TermText(waived.Single(w => w.Id == entry.WaiverId).AcademicTerm)}",
                _ => $"Receipt {numbers.GetValueOrDefault(returned.Single(r => r.Id == entry.RefundId).PaymentId)}"
            };
            lines.Add(new LedgerLineDto(entry.EntryDate, entry.EntryType.ToString(), text, entry.Reason, entry.Amount, balance));
        }

        lines.Reverse();
        return lines;
    }

    public static string Money(decimal amount) => "৳ " + amount.ToString("#,##0.00", CultureInfo.InvariantCulture);
}
