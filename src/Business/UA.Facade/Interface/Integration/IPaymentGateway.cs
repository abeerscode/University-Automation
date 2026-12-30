namespace UA.Facade.Interface.Integration;

/// <summary>The channel for online payment (SR-19, ADR-0009). It never sees card data, and neither do we: the payer enters it on the page of the gateway.</summary>
public interface IPaymentGateway
{
    /// <summary>False while no gateway is set up; then the bank booth is the only way to pay.</summary>
    bool IsAvailable { get; }

    /// <summary>A name of <see cref="Entities.Finance.Enums.PaymentGateway"/>, also the last part of the address for its callbacks.</summary>
    string Code { get; }

    /// <summary>What the payer reads.</summary>
    string Name { get; }

    /// <summary>What the gateway adds for the payer (FR-FIN-17); 0 for none.</summary>
    decimal FindServiceCharge(decimal amount);

    /// <summary>Announces the payment to the gateway.</summary>
    /// <returns>The address of the page where the payer pays.</returns>
    /// <exception cref="GatewayUnavailableException">The gateway does not answer (NFR-INT-04).</exception>
    Task<string> StartAsync(string orderNo, decimal amount, decimal serviceCharge, CancellationToken cancellationToken = default);

    /// <summary>Checks the signature of a callback and reads it (NFR-INT-01).</summary>
    GatewayMessage ReadCallback(string payload, string? signature);

    /// <summary>Asks what became of a payment (NFR-INT-03).</summary>
    /// <exception cref="GatewayUnavailableException">The gateway does not answer.</exception>
    Task<GatewayAnswer> AskAsync(string orderNo, CancellationToken cancellationToken = default);
}

/// <summary>Only in development: lets a tester decide what the invented gateway answers.</summary>
public interface IGatewaySimulator
{
    /// <summary>Null for an order that was not announced since the site started.</summary>
    (decimal Amount, decimal ServiceCharge)? Find(string orderNo);

    /// <summary>Settles the order at the gateway.</summary>
    /// <returns>The callback with its signature, as the gateway would send it; null when the message gets lost.</returns>
    (string Payload, string Signature)? Settle(string orderNo, SimulatedPayment choice);
}

public enum SimulatedPayment
{
    Paid,
    OtherAmount,
    Failed,
    PaidWithoutMessage
}

public enum GatewayOutcome
{
    Pending,
    Paid,
    Failed
}

/// <param name="Amount">Without the service charge.</param>
/// <param name="FailureReason">For the payer.</param>
public sealed record GatewayAnswer(GatewayOutcome Outcome, string? TransactionId = null, decimal? Amount = null, string? FailureReason = null);

/// <param name="IsVerified">The signature was right. Nothing else of the message may be used when it was not.</param>
/// <param name="SafePayload">The message without anything that could be card or wallet data (NFR-INT-06).</param>
public sealed record GatewayMessage(bool IsVerified, string? OrderNo, GatewayAnswer Answer, string? SafePayload);

public sealed class GatewayUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);
