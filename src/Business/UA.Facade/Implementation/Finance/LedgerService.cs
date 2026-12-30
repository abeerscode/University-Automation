using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Finance;
using UA.Facade.Rules.Finance;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>FR-FIN-06 to FR-FIN-11. Every change goes through <see cref="LedgerBook"/>.</summary>
internal sealed class LedgerService(
    IRepository<LedgerAccount> accounts, IRepository<Payment> payments, LedgerView view, LedgerBook book, RegistrationBook registrations, IAccessService access, IClock clock, IUnitOfWork unitOfWork)
    : ILedgerService
{
    public async Task<PagedResult<LedgerListItemDto>> SearchAsync(LedgerSearchRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.LedgerView, null, cancellationToken);
        var query = accounts.Query().AsNoTracking().Where(a => a.StudentId != null);
        if (request.DepartmentId is { } departmentId)
            query = query.Where(a => a.Student!.Section.Batch.Program.DepartmentId == departmentId);
        if (!string.IsNullOrWhiteSpace(request.Text))
        {
            var text = request.Text.Trim();
            query = query.Where(a => a.StudentId!.Contains(text) || a.Student!.NameEnglish.Contains(text));
        }
        if (request.OnlyWithCredit)
            query = query.Where(a => a.Payments.Any(p => p.ReversedAt == null
                && p.Amount > p.Allocations.Where(x => x.ReleasedAt == null).Sum(x => x.Amount) + p.Refunds.Where(r => r.Status != RefundStatus.Cancelled).Sum(r => r.Amount)));

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderBy(a => a.StudentId).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).Select(a => new
        {
            a.StudentId, a.Student!.NameEnglish, a.Student.Section.Batch.Program.Code, a.Student.Section.Batch.AdmissionYear, a.Student.Section.Name, a.Student.Status,
            Balance = a.Entries.Sum(e => e.Amount)
        }).ToListAsync(cancellationToken);
        return new PagedResult<LedgerListItemDto>([.. rows.Select(r => new LedgerListItemDto(
            r.StudentId!, r.NameEnglish, r.Code, r.AdmissionYear, r.Name, r.Status.ToString(), r.Balance))], page, ListPaging.PageSize, total);
    }

    public async Task<LedgerDto> GetAsync(string studentId, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.LedgerView, null, cancellationToken);
        var rights = new LedgerRightsDto(await MayAsync(Permissions.BankDepositRecord), await MayAsync(Permissions.PaymentReverse), await MayAsync(Permissions.RefundManage),
            await MayAsync(Permissions.WaiverManage));
        return await view.FindAsync(studentId, rights, cancellationToken) ?? throw new NotFoundException("There is no ledger for this student ID. Search for the student in the list.");

        async Task<bool> MayAsync(string permission) => (await access.FindScopeAsync(permission, cancellationToken)).IsUniversityWide;
    }

    public async Task<DepositResultDto> RecordDepositAsync(BankDepositRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.BankDepositRecord, null, cancellationToken);
        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount)
            throw Refuse("Enter the amount of the slip in Taka, more than 0, with at most two decimals.");
        if (request.PaidOn > clock.Today)
            throw Refuse("The day of the deposit is still to come. Enter the date on the slip.");
        var slip = request.BankSlipNumber.Trim();
        if (await payments.Query().Where(p => p.BankSlipNumber == slip && p.ReversedAt == null).Select(p => p.LedgerAccount.StudentId).FirstOrDefaultAsync(cancellationToken) is { } used)
            throw Refuse($"The slip {slip} is recorded already, for {used}. Compare the number with the paper.");

        var payment = new Payment { Channel = PaymentChannel.BankBooth, BankSlipNumber = slip, Amount = request.Amount, PaidOn = request.PaidOn };
        await ChangeAsync(request.StudentId, request.RowVersion, async account =>
        {
            var chosen = account.Dues.Where(d => request.DueIds.Contains(d.Id)).ToList();
            if (chosen.Count != request.DueIds.Distinct().Count() || chosen.Exists(d => d.Status != DueStatus.Open))
                throw Refuse("One of the dues is not open any more. Open the ledger again and choose once more.");
            await book.ReceiveAsync(account, payment, chosen, cancellationToken);
        }, cancellationToken);
        var recorded = (await view.FindAsync(request.StudentId, LedgerRightsDto.None, cancellationToken))!.Payments.Single(p => p.Id == payment.Id);
        return new DepositResultDto(recorded.ReceiptNo, recorded.Credit, request.DueIds.Distinct().Count() - recorded.Paid.Count);
    }

    public async Task UseCreditAsync(string studentId, string rowVersion, int paymentId, int dueId, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.BankDepositRecord, null, cancellationToken);
        await ChangeAsync(studentId, rowVersion, account =>
        {
            book.UseCredit(account, account.FindPayment(paymentId), account.FindDue(dueId));
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public async Task ReverseAsync(ReversePaymentRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.PaymentReverse, null, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new BusinessRuleException("FR-FIN-11", "The reason is missing. Say what was wrong with the entry.");
        await ChangeAsync(request.StudentId, request.RowVersion,
            account => book.ReverseAsync(account, account.FindPayment(request.PaymentId), request.Reason.Trim(), request.NewDueDate, cancellationToken), cancellationToken);
    }

    public async Task<FileDownload> GetReceiptAsync(int paymentId, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.LedgerView, null, cancellationToken);
        return await view.PrintReceiptAsync(paymentId, null, cancellationToken);
    }

    private Task ChangeAsync(string studentId, string rowVersion, Func<LedgerAccount, Task> change, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var account = await book.OpenAsync(studentId, cancellationToken);
            account.RequireVersion(rowVersion);
            await change(account);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            if (book.Finish())
                await unitOfWork.SaveChangesAsync(cancellationToken);
            await registrations.FollowLedgerAsync(account, cancellationToken); // FR-ACA-08: the transaction saves it
        }, cancellationToken);

    private static BusinessRuleException Refuse(string message) => new("FR-FIN-06", message);
}

/// <summary>The first checks of every change of a ledger.</summary>
internal static class LedgerAccountExtensions
{
    public static void RequireVersion(this LedgerAccount account, string rowVersion)
    {
        if (Convert.ToBase64String(account.RowVersion) != rowVersion)
            throw new ConcurrencyException();
    }

    public static Payment FindPayment(this LedgerAccount account, int id) => account.Payments.SingleOrDefault(p => p.Id == id)
        ?? throw new NotFoundException("This payment is not in the ledger of the student. Open the ledger again.");

    public static Due FindDue(this LedgerAccount account, int id) => account.Dues.SingleOrDefault(d => d.Id == id)
        ?? throw new NotFoundException("This due is not in the ledger of the student. Open the ledger again.");
}
