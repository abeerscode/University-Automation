using UA.Entities.Finance.Enums;

namespace UA.Facade.Rules.Finance;

/// <summary>What an answer of the gateway means for an attempt to pay (FR-FIN-05, FR-FIN-08, NFR-INT-02, NFR-INT-03, NFR-INT-05).</summary>
public static class GatewayRule
{
    public const string RuleId = "FR-FIN-05";

    /// <summary>NFR-INT-03: the first question comes after 30 minutes, the next ones every 10 minutes, for 24 hours.</summary>
    public static readonly TimeSpan FirstCheckAfter = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan CheckFor = TimeSpan.FromHours(24);

    public const string SameAmount = "Same amount";

    /// <summary>FR-FIN-13: the money that the gateway paid out against the payment in the ledger.</summary>
    public static string Compare(decimal? settled, decimal? recorded) =>
        settled is null ? "Not settled" : recorded is null ? "Not recorded" : settled == recorded ? SameAmount : "Other amount";

    /// <summary>When to ask next; null when the time is over and the attempt becomes Unconfirmed.</summary>
    public static DateTimeOffset? NextCheck(DateTimeOffset startedAt, DateTimeOffset now) =>
        now + CheckEvery <= startedAt + FirstCheckAfter + CheckFor ? now + CheckEvery : null;

    /// <summary>
    /// The new state after a final answer; null when the answer changes nothing. A successful attempt never changes again, and a late success wins
    /// over a failure that was reported before.
    /// </summary>
    /// <param name="received">What was paid without the service charge; null when the payment failed.</param>
    public static GatewayPaymentStatus? Decide(GatewayPaymentStatus current, decimal amount, decimal? received) => (current, received) switch
    {
        (GatewayPaymentStatus.Successful or GatewayPaymentStatus.Mismatch, _) => null,
        (GatewayPaymentStatus.Failed, null) => null,
        (_, null) => GatewayPaymentStatus.Failed,
        _ => received == amount ? GatewayPaymentStatus.Successful : GatewayPaymentStatus.Mismatch
    };
}
