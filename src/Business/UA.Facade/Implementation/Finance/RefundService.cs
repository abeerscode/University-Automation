using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>FR-FIN-12, BR-40: the Accountant returns money on an approval. The transfer itself is made outside the system.</summary>
internal sealed class RefundService(
    IRepository<Refund> refunds, IRepository<Receipt> receipts, IRepository<Registration> registrations, LedgerBook book, IApprovalReferenceService approvals,
    IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IRefundService
{
    private const string RuleId = "BR-40";

    public async Task<RefundListDto> ListAsync(string? status, int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RefundManage, null, cancellationToken);
        var query = refunds.Query().AsNoTracking();
        var pending = await query.CountAsync(r => r.Status == RefundStatus.RefundPending, cancellationToken);
        if (Enum.TryParse<RefundStatus>(status, out var chosen))
            query = query.Where(r => r.Status == chosen);
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var rows = await Detailed(query).OrderBy(r => r.Status == RefundStatus.RefundPending ? 0 : 1).ThenByDescending(r => r.Id)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).ToListAsync(cancellationToken);
        return new RefundListDto(new PagedResult<RefundDto>(await ToDtosAsync(rows, cancellationToken), page, ListPaging.PageSize, total), pending);
    }

    public async Task<RefundDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RefundManage, null, cancellationToken);
        var refund = await Detailed(refunds.Query().AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken) ?? throw NotFound();
        return (await ToDtosAsync([refund], cancellationToken))[0];
    }

    public async Task RecordAsync(RefundRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RefundManage, null, cancellationToken);
        if (!Enum.TryParse<RefundMethod>(request.Method, out var method))
            throw Refuse("Choose how the money is returned.");
        if (string.IsNullOrWhiteSpace(request.Reason) || string.IsNullOrWhiteSpace(request.AccountReference))
            throw Refuse("Enter the reason and the account to which the money goes.");
        if (decimal.Round(request.Amount, 2) != request.Amount)
            throw Refuse("Enter the amount in Taka with at most two decimals.");
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var account = await book.OpenAsync(request.StudentId, cancellationToken);
            account.RequireVersion(request.RowVersion);
            var approvalId = await approvals.RequireAsync(request.ApprovalReference, ApprovalTypeCodes.Refund, account.Student!.Section.Batch.Program.DepartmentId,
                cancellationToken: cancellationToken);
            var payment = account.FindPayment(request.PaymentId);
            if (request.CancelDueId is { } dueId)
            {
                if (await registrations.Query().AnyAsync(r => r.SemesterFeeDueId == dueId && r.Status != RegistrationStatus.Cancelled, cancellationToken))
                    throw Refuse("This fee belongs to a registration that holds. The registration is cancelled first; that makes the money a credit.");
                if (!payment.Allocations.Any(a => a.DueId == dueId && a.ReleasedAt is null))
                    throw Refuse("This payment does not pay that due. Open the ledger again.");
                await book.CancelAsync(account, account.FindDue(dueId), request.Reason.Trim(), cancellationToken);
            }

            await book.ReturnAsync(account, payment, new Refund
            {
                Amount = request.Amount, Reason = request.Reason.Trim(), Method = method, AccountReference = request.AccountReference.Trim(), ApprovalRecordId = approvalId,
                Status = RefundStatus.RefundPending
            }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public Task CompleteAsync(int id, string transferReference, DateOnly refundedOn, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, (_, refund) =>
        {
            if (string.IsNullOrWhiteSpace(transferReference))
                throw Refuse("Enter the reference of the transfer, from the bank or the gateway.");
            if (refundedOn > clock.Today || refundedOn < DateOnly.FromDateTime(refund.CreatedAt.DateTime))
                throw Refuse("The day of the transfer lies between the day the refund was recorded and today.");
            (refund.Status, refund.TransferReference, refund.RefundedOn) = (RefundStatus.Refunded, transferReference.Trim(), refundedOn);
            return Task.CompletedTask;
        }, cancellationToken);

    public Task CancelAsync(int id, string reason, CancellationToken cancellationToken = default) =>
        ChangeAsync(id, (account, refund) => string.IsNullOrWhiteSpace(reason) ? throw Refuse("The reason is missing. Say why the money is not returned.")
            : book.CancelRefundAsync(account, refund, reason.Trim(), cancellationToken), cancellationToken);

    private async Task ChangeAsync(int id, Func<LedgerAccount, Refund, Task> change, CancellationToken cancellationToken)
    {
        await access.RequireForAsync(Permissions.RefundManage, null, cancellationToken);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var accountId = await refunds.Query().Where(r => r.Id == id).Select(r => (int?)r.LedgerAccountId).SingleOrDefaultAsync(cancellationToken) ?? throw NotFound();
            var account = await book.OpenAsync(accountId, cancellationToken);
            var refund = account.Payments.SelectMany(p => p.Refunds).Single(r => r.Id == id);
            if (refund.Status != RefundStatus.RefundPending)
                throw Refuse("This refund is finished already. Open the list again.");
            await change(account, refund);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    private static IQueryable<Refund> Detailed(IQueryable<Refund> query) =>
        query.Include(r => r.ApprovalRecord).Include(r => r.Payment).ThenInclude(p => p.LedgerAccount).ThenInclude(a => a.Student);

    private async Task<List<RefundDto>> ToDtosAsync(List<Refund> rows, CancellationToken cancellationToken)
    {
        var ids = rows.Select(r => r.PaymentId).ToList();
        var numbers = await receipts.Query().Where(r => ids.Contains(r.PaymentId)).ToDictionaryAsync(r => r.PaymentId, r => r.ReceiptNo, cancellationToken);
        return [.. rows.Select(r => LedgerView.ToDto(r, r.Payment.LedgerAccount.StudentId ?? "", r.Payment.LedgerAccount.Student?.NameEnglish ?? "",
            numbers.GetValueOrDefault(r.PaymentId, ""), withAccount: true))];
    }

    private static NotFoundException NotFound() => new("This refund does not exist. Choose one from the list.");

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
