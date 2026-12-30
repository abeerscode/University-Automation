using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Finance;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>FR-FIN-05, FR-FIN-08, FR-FIN-17: a person pays the own dues through the gateway.</summary>
internal sealed class OnlinePaymentService(
    IRepository<LedgerAccount> accounts, IRepository<GatewayPayment> attempts, IRepository<Payment> payments, IRepository<Receipt> receipts, IPaymentGateway gateway,
    IVerificationTokenGenerator random, ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IOnlinePaymentService
{
    private const string RuleId = GatewayRule.RuleId;

    public bool IsAvailable => gateway.IsAvailable;

    public async Task<OnlinePaymentPlanDto> PlanAsync(IReadOnlyList<int> dueIds, CancellationToken cancellationToken = default)
    {
        var (account, dues) = await FindDuesAsync(dueIds, cancellationToken);
        var ids = dues.Select(d => d.Id).ToList();
        var waiting = await attempts.Query().AnyAsync(a => a.LedgerAccountId == account.Id && a.Status == GatewayPaymentStatus.Pending && a.Dues.Any(d => ids.Contains(d.DueId)), cancellationToken);
        var amount = dues.Sum(DueRule.ToPay);
        return new OnlinePaymentPlanDto(gateway.Name, [.. dues.Select(d => LedgerView.ToDto(d, clock.Today))], amount, gateway.FindServiceCharge(amount), waiting);
    }

    public async Task<string> StartAsync(IReadOnlyList<int> dueIds, decimal shownTotal, CancellationToken cancellationToken = default)
    {
        var (account, dues) = await FindDuesAsync(dueIds, cancellationToken);
        var amount = dues.Sum(DueRule.ToPay);
        var charge = gateway.FindServiceCharge(amount);
        if (amount + charge != shownTotal)
            throw Refuse("The amount has changed since you opened the page. Choose the dues again.");

        var attempt = new GatewayPayment
        {
            LedgerAccountId = account.Id, Gateway = Enum.Parse<PaymentGateway>(gateway.Code), Amount = amount, ServiceCharge = charge, Status = GatewayPaymentStatus.Pending,
            OrderNo = string.Create(CultureInfo.InvariantCulture, $"UAS{clock.Today:yyMMdd}{random.CreateLinkToken()[..20]}"), NextCheckAt = clock.Now + GatewayRule.FirstCheckAfter
        };
        foreach (var due in dues)
            attempt.Dues.Add(new GatewayPaymentDue { DueId = due.Id, LedgerAccountId = account.Id, Amount = DueRule.ToPay(due) });
        await attempts.AddAsync(attempt, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // first, so that a fast callback finds it
        try
        {
            return await gateway.StartAsync(attempt.OrderNo, amount, charge, cancellationToken);
        }
        catch (GatewayUnavailableException)
        {
            (attempt.Status, attempt.CompletedAt, attempt.NextCheckAt, attempt.FailureReason) = (GatewayPaymentStatus.Failed, clock.Now, null, "The gateway did not answer.");
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new BusinessRuleException("NFR-INT-04", "The payment gateway does not answer now. Nothing was paid and your dues are as they were. Try again later, or pay at the bank booth of the university.");
        }
    }

    public async Task<OnlinePaymentDto> GetAsync(string orderNo, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new AccessDeniedException("Only a signed-in person has payments.");
        var attempt = await attempts.Query().AsNoTracking().SingleOrDefaultAsync(a => a.OrderNo == orderNo && a.LedgerAccount.Student!.UserAccountId == userId, cancellationToken)
            ?? throw new NotFoundException("This payment does not exist. Open My fees and choose the dues again.");
        var paymentId = await payments.Query().Where(p => p.GatewayPaymentId == attempt.Id).Select(p => (int?)p.Id).SingleOrDefaultAsync(cancellationToken);
        var receiptNo = paymentId is null ? null : await receipts.Query().Where(r => r.PaymentId == paymentId).Select(r => r.ReceiptNo).SingleOrDefaultAsync(cancellationToken);
        return new OnlinePaymentDto(attempt.OrderNo, attempt.Status.ToString(), attempt.Amount, attempt.ServiceCharge, attempt.CreatedAt, attempt.TransactionId, attempt.FailureReason,
            paymentId, receiptNo);
    }

    private async Task<(LedgerAccount Account, List<Due> Dues)> FindDuesAsync(IReadOnlyList<int> dueIds, CancellationToken cancellationToken)
    {
        if (!gateway.IsAvailable)
            throw Refuse("Online payment is not open yet. Pay at the bank booth of the university.");
        var userId = currentUser.UserId ?? throw new AccessDeniedException("Only a signed-in person has dues.");
        var account = await accounts.Query().AsNoTracking().AsSplitQuery().Include(a => a.Dues.Where(d => d.Status == DueStatus.Open)).ThenInclude(d => d.Waivers)
            .Include(a => a.Dues.Where(d => d.Status == DueStatus.Open)).ThenInclude(d => d.AcademicTerm)
            .Include(a => a.Dues.Where(d => d.Status == DueStatus.Open)).ThenInclude(d => d.Allocations)
            .SingleOrDefaultAsync(a => a.Student!.UserAccountId == userId, cancellationToken) ?? throw new NotFoundException("Your account has no dues.");
        var chosen = account.Dues.Where(d => dueIds.Contains(d.Id)).OrderBy(d => d.DueDate).ThenBy(d => d.Id).ToList();
        if (chosen.Count == 0)
            throw Refuse("Choose at least one due that is still to be paid.");
        return chosen.Count == dueIds.Distinct().Count() ? (account, chosen) : throw Refuse("One of the dues is not to be paid any more. Open My fees and choose again.");
    }

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
