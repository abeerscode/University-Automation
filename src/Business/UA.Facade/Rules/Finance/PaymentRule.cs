using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.Facade.Rules.Finance;

/// <summary>FR-FIN-08, FR-FIN-11, FR-FIN-12: a payment settles whole dues; the rest is a credit, which is used once.</summary>
public static class PaymentRule
{
    public const string RuleId = "FR-FIN-08";

    /// <summary>What a payment neither settles nor returns. A reversed payment has none.</summary>
    /// <param name="payment">With its allocations and refunds.</param>
    public static decimal Credit(Payment payment) => payment.ReversedAt is not null ? 0
        : payment.Amount - payment.Allocations.Where(a => a.ReleasedAt is null).Sum(a => a.Amount)
            - payment.Refunds.Where(r => r.Status != RefundStatus.Cancelled).Sum(r => r.Amount);

    /// <summary>The chosen dues that the money covers in full, the one that is due first at the front (BR-39).</summary>
    public static IReadOnlyList<(Due Due, decimal Amount)> Settle(decimal amount, IEnumerable<Due> chosen)
    {
        List<(Due, decimal)> settled = [];
        foreach (var due in chosen.Where(d => d.Status == DueStatus.Open).OrderBy(d => d.DueDate).ThenBy(d => d.Id))
        {
            var toPay = DueRule.ToPay(due);
            if (toPay <= 0 || toPay > amount)
                continue;
            settled.Add((due, toPay));
            amount -= toPay;
        }

        return settled;
    }

    /// <summary>A wrong bank entry is taken back as a whole, and only while no money of it went back to the person.</summary>
    public static string? FindReversalProblem(Payment payment) =>
        payment.Channel == PaymentChannel.Online ? "Online money did arrive, so its entry stays. To return it, record a refund."
        : payment.ReversedAt is not null ? "This payment is reversed already. Nothing needs to be done."
        : payment.Refunds.Any(r => r.Status != RefundStatus.Cancelled) ? "Money of this payment was refunded, so it cannot be reversed. Cancel the refund first, if the transfer was not made."
        : null;

    /// <summary>BR-40: at most the credit of its own payment goes back.</summary>
    public static string? FindRefundProblem(Payment payment, decimal amount) =>
        payment.ReversedAt is not null ? "This payment is reversed, so there is no money to return."
        : amount <= 0 ? "Enter the amount to return, more than 0."
        : amount > Credit(payment) ? "This is more than the credit of the payment. Cancel the due that it paid first, or enter a smaller amount."
        : null;
}
