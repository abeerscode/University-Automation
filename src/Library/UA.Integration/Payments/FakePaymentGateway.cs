using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using UA.Facade.Interface.Integration;

namespace UA.Integration.Payments;

/// <summary>
/// Development only: an invented gateway that remembers its orders while the site runs, and signs its messages with a key that nobody else has
/// (Q-01, ADR-0009). No money moves.
/// </summary>
internal sealed class FakePaymentGateway : IPaymentGateway, IGatewaySimulator
{
    /// <summary>Invented, so that the charge can be seen before paying (FR-FIN-17).</summary>
    private const decimal ChargeRate = 0.015m;

    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);
    private readonly ConcurrentDictionary<string, Order> _orders = new(StringComparer.Ordinal);

    public bool IsAvailable => true;

    public string Code => "Fake";

    public string Name => "Test gateway";

    public decimal FindServiceCharge(decimal amount) => decimal.Round(amount * ChargeRate, 2, MidpointRounding.AwayFromZero);

    public Task<string> StartAsync(string orderNo, decimal amount, decimal serviceCharge, CancellationToken cancellationToken = default)
    {
        _orders[orderNo] = new Order(amount, serviceCharge, new GatewayAnswer(GatewayOutcome.Pending));
        return Task.FromResult($"/Finance/TestGateway/Index/{orderNo}");
    }

    public GatewayMessage ReadCallback(string payload, string? signature)
    {
        var nothing = new GatewayMessage(false, null, new GatewayAnswer(GatewayOutcome.Pending), null);
        try
        {
            var message = JsonSerializer.Deserialize<Message>(payload);
            if (message is null)
                return nothing;
            var isVerified = signature is not null
                && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(payload)), Encoding.ASCII.GetBytes(signature));
            var outcome = Enum.TryParse<GatewayOutcome>(message.Status, out var status) ? status : GatewayOutcome.Pending;
            return new GatewayMessage(isVerified, message.OrderNo, new GatewayAnswer(outcome, message.TransactionId, message.Amount, message.Reason), JsonSerializer.Serialize(message));
        }
        catch (JsonException)
        {
            return nothing;
        }
    }

    public Task<GatewayAnswer> AskAsync(string orderNo, CancellationToken cancellationToken = default) =>
        Task.FromResult(_orders.TryGetValue(orderNo, out var order) ? order.Answer : new GatewayAnswer(GatewayOutcome.Pending));

    public (decimal Amount, decimal ServiceCharge)? Find(string orderNo) => _orders.TryGetValue(orderNo, out var order) ? (order.Amount, order.ServiceCharge) : null;

    public (string Payload, string Signature)? Settle(string orderNo, SimulatedPayment choice)
    {
        if (!_orders.TryGetValue(orderNo, out var order))
            return null;
        if (order.Answer.Outcome == GatewayOutcome.Pending)
        {
            var transactionId = string.Create(CultureInfo.InvariantCulture, $"TEST{RandomNumberGenerator.GetInt32(100_000_000):D8}{RandomNumberGenerator.GetInt32(100_000_000):D8}");
            order = order with
            {
                Answer = choice switch
                {
                    SimulatedPayment.Failed => new GatewayAnswer(GatewayOutcome.Failed, FailureReason: "The payer stopped the payment."),
                    SimulatedPayment.OtherAmount => new GatewayAnswer(GatewayOutcome.Paid, transactionId, order.Amount + 100m),
                    _ => new GatewayAnswer(GatewayOutcome.Paid, transactionId, order.Amount)
                }
            };
            _orders[orderNo] = order;
        }

        if (choice == SimulatedPayment.PaidWithoutMessage)
            return null;
        var payload = JsonSerializer.Serialize(new Message(orderNo, order.Answer.TransactionId, order.Answer.Amount, order.Answer.Outcome.ToString(), order.Answer.FailureReason));
        return (payload, Sign(payload));
    }

    private string Sign(string payload) => Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload)));

    private sealed record Order(decimal Amount, decimal ServiceCharge, GatewayAnswer Answer);

    private sealed record Message(string? OrderNo, string? TransactionId, decimal? Amount, string? Status, string? Reason);
}
