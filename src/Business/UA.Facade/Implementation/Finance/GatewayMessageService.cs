using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Finance;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>The callbacks of the gateway and the questions of the job (FR-FIN-05, NFR-INT-01 to NFR-INT-03).</summary>
internal sealed class GatewayMessageService(
    IRepository<GatewayPayment> attempts, IRepository<GatewayCallback> callbacks, IRepository<SecurityIncident> incidents, GatewayAttempts book, IPaymentGateway gateway,
    IEnumerable<IGatewaySimulator> simulators, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IGatewayCallbackService, IGatewayCheckService, ITestGatewayService
{
    public async Task<CallbackResult> ReceiveAsync(string gatewayCode, string payload, string? signature, CancellationToken cancellationToken = default)
    {
        if (!gateway.IsAvailable || !string.Equals(gateway.Code, gatewayCode, StringComparison.OrdinalIgnoreCase))
            return CallbackResult.Unknown;
        var message = gateway.ReadCallback(payload, signature);
        var result = CallbackResult.Accepted;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var row = new GatewayCallback
            {
                Gateway = Enum.Parse<PaymentGateway>(gateway.Code), ReceivedAt = clock.Now, SourceAddress = auditContext.SourceAddress, IsVerified = message.IsVerified,
                OrderNo = Shorten(message.OrderNo, 40), TransactionId = Shorten(message.Answer.TransactionId, 100), Amount = Fit(message.Answer.Amount), Payload = Shorten(message.SafePayload, 4000)!
            };
            (row.Outcome, result) = await DecideAsync(row, message, cancellationToken);
            await callbacks.AddAsync(row, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<int>> FindDueAsync(CancellationToken cancellationToken = default) => !gateway.IsAvailable ? [] :
        await attempts.Query().Where(a => a.NextCheckAt != null && a.NextCheckAt <= clock.Now).OrderBy(a => a.NextCheckAt).Take(100).Select(a => a.Id).ToListAsync(cancellationToken);

    public async Task CheckAsync(int id, CancellationToken cancellationToken = default)
    {
        var orderNo = await attempts.Query().Where(a => a.Id == id).Select(a => a.OrderNo).SingleAsync(cancellationToken);
        GatewayAnswer answer;
        try
        {
            answer = await gateway.AskAsync(orderNo, cancellationToken);
        }
        catch (GatewayUnavailableException)
        {
            answer = new GatewayAnswer(GatewayOutcome.Pending); // no answer is no final status
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var attempt = await attempts.Query().Include(a => a.Dues).SingleAsync(a => a.Id == id, cancellationToken);
            if (attempt.Status != GatewayPaymentStatus.Pending)
                return; // a callback was faster
            if (await IsUsedElsewhereAsync(attempt, answer.TransactionId, cancellationToken) || !await book.ApplyAsync(attempt, answer, cancellationToken))
            {
                attempt.NextCheckAt = GatewayRule.NextCheck(attempt.CreatedAt, clock.Now);
                if (attempt.NextCheckAt is null)
                    attempt.Status = GatewayPaymentStatus.Unconfirmed;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public (decimal Amount, decimal ServiceCharge)? Find(string orderNo) => simulators.FirstOrDefault()?.Find(orderNo);

    public async Task SettleAsync(string orderNo, string choice, CancellationToken cancellationToken = default)
    {
        if (Enum.TryParse<SimulatedPayment>(choice, out var chosen) && simulators.FirstOrDefault()?.Settle(orderNo, chosen) is { } message)
            await ReceiveAsync(gateway.Code, message.Payload, message.Signature, cancellationToken);
    }

    private async Task<(GatewayCallbackOutcome, CallbackResult)> DecideAsync(GatewayCallback row, GatewayMessage message, CancellationToken cancellationToken)
    {
        if (!message.IsVerified)
        {
            await ReportAsync("A payment message had no valid signature of the gateway. It was refused and changed nothing.", cancellationToken);
            return (GatewayCallbackOutcome.Rejected, CallbackResult.Rejected);
        }

        var attempt = await attempts.Query().Include(a => a.Dues).SingleOrDefaultAsync(a => a.OrderNo == message.OrderNo, cancellationToken);
        if (attempt is null)
            return (GatewayCallbackOutcome.Unknown, CallbackResult.Unknown);
        row.GatewayPaymentId = attempt.Id;
        if (await IsUsedElsewhereAsync(attempt, message.Answer.TransactionId, cancellationToken))
        {
            await ReportAsync("The gateway named a transaction for a second payment. The message was refused and changed nothing.", cancellationToken);
            return (GatewayCallbackOutcome.Rejected, CallbackResult.Rejected);
        }

        return (await book.ApplyAsync(attempt, message.Answer, cancellationToken) ? GatewayCallbackOutcome.Applied : GatewayCallbackOutcome.Repeated, CallbackResult.Accepted);
    }

    private async Task<bool> IsUsedElsewhereAsync(GatewayPayment attempt, string? transactionId, CancellationToken cancellationToken) => transactionId is not null
        && await attempts.Query().AnyAsync(a => a.Id != attempt.Id && a.Gateway == attempt.Gateway && a.TransactionId == transactionId, cancellationToken);

    /// <summary>NFR-PRV-05: once a day for an address, so that a flood of messages is one incident.</summary>
    private async Task ReportAsync(string cause, CancellationToken cancellationToken)
    {
        var (address, since) = (auditContext.SourceAddress, clock.Now.AddDays(-1));
        if (!await incidents.Query().AnyAsync(i => i.Cause == cause && i.SourceAddress == address && i.OccurredAt > since, cancellationToken))
            await incidents.AddAsync(new SecurityIncident { OccurredAt = clock.Now, Severity = IncidentSeverity.Medium, Cause = cause, SourceAddress = address }, cancellationToken);
    }

    /// <summary>An amount that no column can hold is wrong in any case; the payload still shows it.</summary>
    private static decimal? Fit(decimal? amount) => amount is { } value && Math.Abs(value) < 1e16m ? decimal.Round(value, 2) : null;

    private static string? Shorten(string? text, int length) => text?.Length > length ? text[..length] : text;
}
