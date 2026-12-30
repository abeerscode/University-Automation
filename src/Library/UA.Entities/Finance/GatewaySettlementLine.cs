using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>What the gateway says it paid to the university, for the reconciliation. (FR-FIN-13)</summary>
public class GatewaySettlementLine : AuditableEntity
{
    /// <summary>The settlement file that the Accountant imported.</summary>
    public int ImportBatchId { get; set; }

    public ImportBatch ImportBatch { get; set; } = null!;

    public PaymentGateway Gateway { get; set; }

    /// <summary>
    /// Matched with fin.GatewayPayment; a line without a match is a finding of the report, so it is no foreign key.
    /// </summary>
    public string TransactionId { get; set; } = "";

    public DateOnly SettledOn { get; set; }

    /// <summary>
    /// The gateway's own number of the line, or the settlement date and the position in the file where it has none.
    /// </summary>
    public string LineReference { get; set; } = "";

    /// <summary>Negative when the gateway took money back.</summary>
    public decimal Amount { get; set; }
}
