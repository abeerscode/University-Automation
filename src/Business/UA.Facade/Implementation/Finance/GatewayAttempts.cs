using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Finance;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>What an answer of the gateway does to an attempt, for the callback and for the job in the same way. It never saves.</summary>
internal sealed class GatewayAttempts(IRepository<Payment> payments, LedgerBook book, RegistrationBook registrations, IClock clock)
{
    /// <summary>Only the right amount becomes a payment; another one waits as a mismatch and settles nothing (NFR-INT-05).</summary>
    /// <param name="attempt">Tracked, with its dues.</param>
    /// <returns>False when nothing changed: the answer is repeated, or not final.</returns>
    public async Task<bool> ApplyAsync(GatewayPayment attempt, GatewayAnswer answer, CancellationToken cancellationToken)
    {
        if (answer.Outcome == GatewayOutcome.Pending || (answer.Outcome == GatewayOutcome.Paid && (string.IsNullOrEmpty(answer.TransactionId) || answer.Amount is null or <= 0 or >= 1e16m)))
            return false;
        var received = answer.Outcome == GatewayOutcome.Paid ? answer.Amount : null;
        if (GatewayRule.Decide(attempt.Status, attempt.Amount, received) is not { } status)
            return false;

        (attempt.Status, attempt.CompletedAt, attempt.NextCheckAt) = (status, clock.Now, null);
        if (status == GatewayPaymentStatus.Failed)
        {
            attempt.FailureReason = string.IsNullOrWhiteSpace(answer.FailureReason) ? "The gateway did not accept the payment."
                : answer.FailureReason.Length > 500 ? answer.FailureReason[..500] : answer.FailureReason;
            return true;
        }

        (attempt.TransactionId, attempt.ReceivedAmount, attempt.FailureReason) = (answer.TransactionId, received, null);
        if (status == GatewayPaymentStatus.Successful && !await payments.Query().AnyAsync(p => p.GatewayPaymentId == attempt.Id, cancellationToken))
        {
            var account = await book.OpenAsync(attempt.LedgerAccountId, cancellationToken);
            var chosen = attempt.Dues.Select(d => d.DueId).ToHashSet();
            await PayAsync(account, attempt, attempt.Amount, [.. account.Dues.Where(d => chosen.Contains(d.Id))], clock.Today, cancellationToken);
        }

        return true;
    }

    /// <summary>Books money of the gateway. A due that was paid or cancelled in the meantime leaves its part as a credit.</summary>
    public async Task PayAsync(LedgerAccount account, GatewayPayment attempt, decimal amount, IReadOnlyCollection<Due> dues, DateOnly paidOn, CancellationToken cancellationToken)
    {
        await book.ReceiveAsync(account, new Payment { Channel = PaymentChannel.Online, GatewayPayment = attempt, Amount = amount, PaidOn = paidOn }, dues, cancellationToken);
        await registrations.FollowLedgerAsync(account, cancellationToken); // FR-ACA-08
    }
}
