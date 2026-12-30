using UA.Facade.Interface.Integration;

namespace UA.Integration.Payments;

/// <summary>Stands in until the university has a contract with a gateway (Q-01, ADR-0009): nobody can pay online, and nothing pretends to work.</summary>
internal sealed class MissingPaymentGateway : IPaymentGateway
{
    public bool IsAvailable => false;

    public string Code => "";

    public string Name => "";

    public decimal FindServiceCharge(decimal amount) => 0;

    public Task<string> StartAsync(string orderNo, decimal amount, decimal serviceCharge, CancellationToken cancellationToken = default) => throw Missing();

    public GatewayMessage ReadCallback(string payload, string? signature) => new(false, null, new GatewayAnswer(GatewayOutcome.Pending), null);

    public Task<GatewayAnswer> AskAsync(string orderNo, CancellationToken cancellationToken = default) => throw Missing();

    private static GatewayUnavailableException Missing() => new("No payment gateway is set up.");
}
