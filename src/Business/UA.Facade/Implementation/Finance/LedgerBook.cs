using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Entities.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>What a step of the system charges a person for (FR-FIN-03).</summary>
/// <param name="FeeType">A constant of <see cref="FeeTypeCodes"/>.</param>
/// <param name="RateDay">The first day of the semester it belongs to, or today for a request.</param>
/// <param name="Description">What the student reads.</param>
/// <param name="DueDate">The last day to pay; null for the days of the fee type, counted from today.</param>
/// <param name="Courses">How many courses of each type, for a fee that is charged by type of course.</param>
internal sealed record Charge(
    string FeeType, int? TermId, DateOnly RateDay, string Description, DateOnly? DueDate = null, IReadOnlyDictionary<CourseType, int>? Courses = null);

/// <summary>
/// The only place that writes dues, payments and ledger lines, so that what is owed, what is settled and the lines of the ledger
/// always agree (FR-FIN-08 to FR-FIN-12, BR-39, BR-40, BR-42). It never saves: the caller does, in the transaction of the step that causes the change.
/// </summary>
internal sealed class LedgerBook(
    IRepository<LedgerAccount> accounts, IRepository<Student> students, IRepository<FeeType> feeTypes, IRepository<FeeRate> rates, IRepository<LedgerEntry> entries,
    IRepository<Receipt> receipts, INotificationQueue notifications, IClock clock)
{
    private FeeType? _openingBalance;

    /// <summary>What a payment pays for a due again with another amount: see <see cref="Finish"/>.</summary>
    private readonly List<(LedgerAccount Account, Payment Payment, Due Due, decimal Amount)> _payAgain = [];

    /// <summary>
    /// The ledger of a student with everything in it, for a change. Its row is written with every change, so its RowVersion finds a payment, a waiver
    /// and a cancellation that meet at the same moment (SR-12).
    /// </summary>
    public async Task<LedgerAccount> OpenAsync(string studentId, CancellationToken cancellationToken)
    {
        var id = await accounts.Query().Where(a => a.StudentId == studentId).Select(a => (int?)a.Id).SingleOrDefaultAsync(cancellationToken);
        if (id is { } known)
            return await OpenAsync(known, cancellationToken);

        // Made with the student; this is for one who came in on another way.
        var student = await students.Query().Include(s => s.UserAccount).Include(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(s => s.StudentId == studentId, cancellationToken) ?? throw new NotFoundException("There is no student with this ID.");
        var account = new LedgerAccount { StudentId = studentId, Student = student };
        await accounts.AddAsync(account, cancellationToken);
        return account;
    }

    public async Task<LedgerAccount> OpenAsync(int accountId, CancellationToken cancellationToken)
    {
        var account = await Whole(accounts.Query()).Include(a => a.Student!).ThenInclude(s => s.UserAccount).SingleOrDefaultAsync(a => a.Id == accountId, cancellationToken)
            ?? throw new NotFoundException("This ledger does not exist. Search for the student in the list.");
        accounts.Update(account);
        return account;
    }

    /// <summary>The ledger with its dues, payments, waivers, refunds and lines.</summary>
    public static IQueryable<LedgerAccount> Whole(IQueryable<LedgerAccount> query) => query.AsSplitQuery()
        .Include(a => a.Student!).ThenInclude(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
        .Include(a => a.Dues).ThenInclude(d => d.FeeType).Include(a => a.Dues).ThenInclude(d => d.Waivers).Include(a => a.Dues).ThenInclude(d => d.Allocations)
        .Include(a => a.Dues).ThenInclude(d => d.AcademicTerm)
        .Include(a => a.Payments).ThenInclude(p => p.Allocations).Include(a => a.Payments).ThenInclude(p => p.Refunds)
        .Include(a => a.Entries);

    /// <summary>Makes a due with the rates of the present batch (FR-FIN-02, FR-FIN-03). Returns null when the amount is 0.</summary>
    public async Task<Due?> ChargeAsync(LedgerAccount account, Charge charge, Waiver? waiver, CancellationToken cancellationToken)
    {
        var (type, inEffect) = await FindRatesAsync(account.Student!.Section.Batch, charge.FeeType, charge.RateDay, cancellationToken);
        List<DueLine> lines = [.. LinesOf(inEffect, charge.Courses).Select(l => new DueLine { FeeRate = l.Rate, Quantity = l.Quantity })];
        if (lines.Count == 0)
            return null;

        var due = new Due
        {
            LedgerAccount = account, FeeType = type, AcademicTermId = charge.TermId, Description = charge.Description, Status = DueStatus.Open,
            Amount = lines.Sum(l => l.FeeRate.Amount * l.Quantity), DueDate = charge.DueDate ?? clock.Today.AddDays(type.DueDays ?? 0)
        };
        foreach (var line in lines)
            due.Lines.Add(line);
        account.Dues.Add(due);
        await WriteAsync(account, LedgerEntryType.Due, due.Amount, e => e.Due = due, null, null, cancellationToken);
        if (waiver is not null)
            await ApplyAsync(account, waiver, due, cancellationToken);
        if (due.Status == DueStatus.Open && account.Student.UserAccount is { } owner)
            await notifications.EnqueueAsync(owner, NotificationEventCodes.DueCreated, $"Due:{Guid.NewGuid():N}", new Dictionary<string, string>
            {
                ["FeeType"] = type.Name, ["Deadline"] = DateText.Show(due.DueDate)
            }, cancellationToken: cancellationToken);
        return due;
    }

    /// <summary>What a student owed before the system (FR-SEC-14). It follows from no rate, so it has no line; nobody is told.</summary>
    /// <param name="account">With its student; its dues need not be loaded.</param>
    public async Task AddOpeningBalanceAsync(LedgerAccount account, decimal amount, DateOnly dueDate, string description, ImportBatch import, CancellationToken cancellationToken)
    {
        _openingBalance ??= await feeTypes.Query().SingleAsync(t => t.Code == FeeTypeCodes.OpeningBalance, cancellationToken);
        var due = new Due
        {
            LedgerAccount = account, FeeType = _openingBalance, Description = description, Status = DueStatus.Open, Amount = amount, DueDate = dueDate, ImportBatch = import
        };
        accounts.Update(account);
        account.Dues.Add(due);
        await WriteAsync(account, LedgerEntryType.Due, amount, e => e.Due = due, null, null, cancellationToken);
    }

    /// <summary>What one unit of a fee costs a student of this batch, to show it before it is charged.</summary>
    /// <param name="batch">With its program.</param>
    public async Task<decimal> FindPriceAsync(Batch batch, string feeType, DateOnly rateDay, CancellationToken cancellationToken) =>
        (await FindRatesAsync(batch, feeType, rateDay, cancellationToken)).Rates[0].Amount;

    /// <summary>What <see cref="ChargeAsync"/> would charge for these courses, to show it before.</summary>
    /// <param name="batch">With its program.</param>
    public async Task<decimal> FindAmountAsync(Batch batch, string feeType, DateOnly rateDay, IReadOnlyDictionary<CourseType, int> courses, CancellationToken cancellationToken) =>
        LinesOf((await FindRatesAsync(batch, feeType, rateDay, cancellationToken)).Rates, courses).Sum(l => l.Rate.Amount * l.Quantity);

    /// <summary>One line for the whole fee, or one for each type of course; nothing that costs 0.</summary>
    private static IEnumerable<(FeeRate Rate, short Quantity)> LinesOf(IReadOnlyList<FeeRate> inEffect, IReadOnlyDictionary<CourseType, int>? courses) =>
        (inEffect[0].CourseType is null ? [(inEffect[0], (short)1)] : inEffect.Select(r => (Rate: r, Quantity: (short)(courses?.GetValueOrDefault(r.CourseType!.Value) ?? 0))))
            .Where(l => l.Quantity > 0 && l.Rate.Amount != 0);

    /// <summary>Cancels a due with its waiver. What was paid for it becomes a credit (FR-FIN-04, FR-FIN-12).</summary>
    public async Task CancelAsync(LedgerAccount account, Due due, string reason, CancellationToken cancellationToken)
    {
        if (due.Status == DueStatus.Cancelled)
            return;
        Release(due, reason);
        foreach (var waiver in due.Waivers.Where(w => w.RevokedAt is null).ToList())
            await RevokeAsync(account, waiver, reason, null, cancellationToken);
        (due.Status, due.CancelledAt, due.CancellationReason) = (DueStatus.Cancelled, clock.Now, reason);
        await WriteAsync(account, LedgerEntryType.DueCancellation, -due.Amount, e => e.Due = due,
            account.Entries.Single(e => e.EntryType == LedgerEntryType.Due && e.DueId == due.Id), reason, cancellationToken);
    }

    /// <summary>Books money that arrived, with its receipt. It settles the chosen dues that it covers in full; the rest is a credit (FR-FIN-06 to FR-FIN-08).</summary>
    /// <param name="payment">New, with its channel, its source, the amount and the day.</param>
    public async Task ReceiveAsync(LedgerAccount account, Payment payment, IReadOnlyCollection<Due> chosen, CancellationToken cancellationToken)
    {
        payment.LedgerAccount = account;
        account.Payments.Add(payment);
        await WriteAsync(account, LedgerEntryType.Payment, -payment.Amount, e => e.Payment = payment, null, null, cancellationToken);
        var settled = PaymentRule.Settle(payment.Amount, chosen);
        foreach (var (due, amount) in settled)
            Allocate(account, payment, due, amount);

        var receipt = new Receipt
        {
            Payment = payment, ReceiptNo = await NextReceiptNoAsync(cancellationToken), PayerName = account.Student!.NameEnglish, PayerReference = account.Student.StudentId
        };
        foreach (var (due, amount) in settled)
            receipt.Lines.Add(new ReceiptLine { LineNo = (byte)(receipt.Lines.Count + 1), Description = due.Description, Amount = amount });
        var rest = payment.Amount - settled.Sum(s => s.Amount);
        if (rest > 0)
            receipt.Lines.Add(new ReceiptLine { LineNo = (byte)(receipt.Lines.Count + 1), Description = "Credit", Amount = rest });
        await receipts.AddAsync(receipt, cancellationToken);
        await notifications.EnqueueAsync(account.Student.UserAccount, NotificationEventCodes.PaymentReceived, $"Payment:{receipt.ReceiptNo}", new Dictionary<string, string>
        {
            ["FeeType"] = settled.Count == 0 ? "a credit" : string.Join(", ", settled.Select(s => s.Due.FeeType.Name).Distinct()), ["ReceiptNo"] = receipt.ReceiptNo
        }, cancellationToken: cancellationToken);
    }

    /// <summary>Uses the credit of a payment for an open due that it covers in full (FIN1, open point 5).</summary>
    public void UseCredit(LedgerAccount account, Payment payment, Due due)
    {
        if (due.Status != DueStatus.Open)
            throw new BusinessRuleException(PaymentRule.RuleId, "This due is not open any more. Open the ledger again.");
        var toPay = DueRule.ToPay(due);
        if (PaymentRule.Credit(payment) < toPay)
            throw new BusinessRuleException(DueRule.RuleId, "The credit does not cover the whole due, and a due is paid in full. Choose a smaller due, or return the credit.");
        // The payment may pay a part of this due already, from before a free-studentship ended.
        if (due.Allocations.SingleOrDefault(x => x.ReleasedAt is null && x.PaymentId == payment.Id) is { } part)
        {
            (part.ReleasedAt, part.ReleaseReason) = (clock.Now, "The payment pays the whole due again");
            due.Status = DueStatus.Settled;
            _payAgain.Add((account, payment, due, part.Amount + toPay));
        }
        else
        {
            Allocate(account, payment, due, toPay);
        }
    }

    /// <summary>
    /// Writes the allocations that replace a released one of the same payment and due. The unique index allows them only after the release is saved, so
    /// a caller saves, calls this, and saves once more when it returns true.
    /// </summary>
    public bool Finish()
    {
        foreach (var (account, payment, due, amount) in _payAgain)
            Allocate(account, payment, due, amount);
        var any = _payAgain.Count > 0;
        _payAgain.Clear();
        return any;
    }

    /// <summary>Takes a wrong bank entry back. Its dues are open again, with a new date where the old one has passed (FR-FIN-11).</summary>
    public async Task ReverseAsync(LedgerAccount account, Payment payment, string reason, DateOnly? newDueDate, CancellationToken cancellationToken)
    {
        if (PaymentRule.FindReversalProblem(payment) is { } problem)
            throw new BusinessRuleException("FR-FIN-11", problem);
        foreach (var allocation in payment.Allocations.Where(a => a.ReleasedAt is null))
        {
            var due = account.Dues.Single(d => d.Id == allocation.DueId);
            (allocation.ReleasedAt, allocation.ReleaseReason) = (clock.Now, reason);
            Reopen(due, newDueDate);
        }

        (payment.ReversedAt, payment.ReversalReason) = (clock.Now, reason);
        await WriteAsync(account, LedgerEntryType.PaymentReversal, payment.Amount, e => e.Payment = payment,
            account.Entries.Single(e => e.EntryType == LedgerEntryType.Payment && e.PaymentId == payment.Id), reason, cancellationToken);
    }

    /// <summary>Reduces the semester fee by a free-studentship (BR-40). Money that paid more than is left becomes a credit; <see cref="Finish"/> writes the lower amounts.</summary>
    public async Task ApplyAsync(LedgerAccount account, Waiver waiver, Due due, CancellationToken cancellationToken)
    {
        (waiver.LedgerAccount, waiver.Due, waiver.Amount) = (account, due, DueRule.Reduction(waiver.Share, due.Amount));
        if (!due.Waivers.Contains(waiver))
            due.Waivers.Add(waiver);
        await WriteAsync(account, LedgerEntryType.Waiver, -waiver.Amount.Value, e => e.Waiver = waiver, null, null, cancellationToken);

        var left = due.Amount - DueRule.Waived(due);
        foreach (var paid in due.Allocations.Where(a => a.ReleasedAt is null).OrderBy(a => a.Id).ToList())
        {
            var part = Math.Min(paid.Amount, left);
            left -= part;
            if (part == paid.Amount)
                continue;
            (paid.ReleasedAt, paid.ReleaseReason) = (clock.Now, "Free-studentship after the payment");
            if (part > 0)
                _payAgain.Add((account, account.Payments.Single(p => p.Id == paid.PaymentId), due, part));
        }

        if (left == 0)
            due.Status = DueStatus.Settled;
    }

    /// <summary>Takes a free-studentship back. The caller reopens the due when it stays.</summary>
    public async Task RevokeAsync(LedgerAccount account, Waiver waiver, string reason, int? approvalRecordId, CancellationToken cancellationToken)
    {
        (waiver.RevokedAt, waiver.RevocationReason, waiver.RevocationApprovalRecordId) = (clock.Now, reason, approvalRecordId);
        if (waiver.Amount is { } amount)
            await WriteAsync(account, LedgerEntryType.WaiverReversal, amount, e => e.Waiver = waiver,
                account.Entries.Single(e => e.EntryType == LedgerEntryType.Waiver && e.WaiverId == waiver.Id), reason, cancellationToken);
    }

    /// <summary>An amount is owed again; a date that has passed needs a new one, so that it is not overdue at once.</summary>
    public void Reopen(Due due, DateOnly? newDueDate)
    {
        due.Status = DueStatus.Open;
        if (due.DueDate >= clock.Today)
            return;
        if (newDueDate is not { } date || date < clock.Today)
            throw new BusinessRuleException(DueRule.RuleId, $"The due date of {due.Description} has passed. Enter a new due date, today or later.");
        due.DueDate = date;
    }

    /// <summary>Books a refund out of the credit of its payment (FR-FIN-12, BR-40).</summary>
    public async Task ReturnAsync(LedgerAccount account, Payment payment, Refund refund, CancellationToken cancellationToken)
    {
        if (PaymentRule.FindRefundProblem(payment, refund.Amount) is { } problem)
            throw new BusinessRuleException("BR-40", problem);
        refund.Payment = payment;
        refund.LedgerAccountId = account.Id;
        payment.Refunds.Add(refund);
        await WriteAsync(account, LedgerEntryType.Refund, refund.Amount, e => e.Refund = refund,
            account.Entries.Single(e => e.EntryType == LedgerEntryType.Payment && e.PaymentId == payment.Id), refund.Reason, cancellationToken);
        await notifications.EnqueueAsync(account.Student!.UserAccount, NotificationEventCodes.RefundRecorded, $"Refund:{Guid.NewGuid():N}",
            new Dictionary<string, string> { ["FeeType"] = "money that you paid" }, cancellationToken: cancellationToken);
    }

    /// <summary>The transfer could not be made: the money is a credit again.</summary>
    public async Task CancelRefundAsync(LedgerAccount account, Refund refund, string reason, CancellationToken cancellationToken)
    {
        (refund.Status, refund.CancellationReason) = (RefundStatus.Cancelled, reason);
        await WriteAsync(account, LedgerEntryType.RefundReversal, -refund.Amount, e => e.Refund = refund,
            account.Entries.Single(e => e.EntryType == LedgerEntryType.Refund && e.RefundId == refund.Id), reason, cancellationToken);
    }

    private async Task<(FeeType Type, IReadOnlyList<FeeRate> Rates)> FindRatesAsync(Batch batch, string feeType, DateOnly rateDay, CancellationToken cancellationToken)
    {
        var type = await feeTypes.Query().SingleAsync(t => t.Code == feeType, cancellationToken);
        var (typeId, departmentId) = (type.Id, batch.Program.DepartmentId);
        var ofDepartment = await rates.Query().Where(r => r.FeeTypeId == typeId && r.DepartmentId == departmentId && r.IsCurrent).ToListAsync(cancellationToken);
        var inEffect = FeeRateRule.InEffect(ofDepartment, batch.AdmissionYear, rateDay);
        return inEffect.Count > 0 ? (type, inEffect)
            : throw new BusinessRuleException(FeeRateRule.RuleId, $"There is no amount for the {type.Name.ToLowerInvariant()} of this department yet. The Accountant sets it under Fees.");
    }

    private static void Allocate(LedgerAccount account, Payment payment, Due due, decimal amount)
    {
        var allocation = new PaymentAllocation { Payment = payment, Due = due, LedgerAccountId = account.Id, Amount = amount };
        payment.Allocations.Add(allocation);
        if (!due.Allocations.Contains(allocation))
            due.Allocations.Add(allocation);
        if (DueRule.ToPay(due) == 0)
            due.Status = DueStatus.Settled;
    }

    private void Release(Due due, string reason)
    {
        foreach (var allocation in due.Allocations.Where(a => a.ReleasedAt is null))
            (allocation.ReleasedAt, allocation.ReleaseReason) = (clock.Now, reason);
    }

    private async Task WriteAsync(LedgerAccount account, LedgerEntryType type, decimal amount, Action<LedgerEntry> source, LedgerEntry? reverses, string? reason,
        CancellationToken cancellationToken)
    {
        var entry = new LedgerEntry
        {
            LedgerAccount = account, EntryType = type, EntryDate = clock.Today, Amount = amount, Reverses = reverses, Reason = reason
        };
        source(entry);
        await entries.AddAsync(entry, cancellationToken);
    }

    /// <summary>FIN1, open point 7: "R-2027-000001", counted per year. Two receipts at the same moment: the unique index lets one through, and the other is tried again.</summary>
    private async Task<string> NextReceiptNoAsync(CancellationToken cancellationToken)
    {
        var prefix = string.Create(CultureInfo.InvariantCulture, $"R-{clock.Today.Year:0000}-");
        var last = await receipts.Query().Where(r => r.ReceiptNo.StartsWith(prefix)).OrderByDescending(r => r.ReceiptNo).Select(r => r.ReceiptNo).FirstOrDefaultAsync(cancellationToken);
        var number = last is null ? 1 : int.Parse(last[prefix.Length..], CultureInfo.InvariantCulture) + 1;
        return prefix + number.ToString("000000", CultureInfo.InvariantCulture);
    }
}
