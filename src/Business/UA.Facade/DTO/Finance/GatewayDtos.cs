using UA.Framework.Common;

namespace UA.Facade.DTO.Finance;

/// <summary>What the payer sees before going to the gateway (FR-FIN-17).</summary>
/// <param name="Waiting">Some of the dues are part of a payment that has no answer yet.</param>
public sealed record OnlinePaymentPlanDto(string GatewayName, IReadOnlyList<DueDto> Dues, decimal Amount, decimal ServiceCharge, bool Waiting)
{
    public decimal Total => Amount + ServiceCharge;
}

/// <param name="Status">Pending, Successful, Failed, Unconfirmed or Mismatch.</param>
/// <param name="PaymentId">For the receipt.</param>
public sealed record OnlinePaymentDto(
    string OrderNo, string Status, decimal Amount, decimal ServiceCharge, DateTimeOffset StartedAt, string? TransactionId, string? FailureReason, int? PaymentId, string? ReceiptNo);

/// <summary>What was done with a callback; the web host answers the gateway with it.</summary>
public enum CallbackResult
{
    Accepted,
    Rejected,
    Unknown
}

public sealed record ReconciliationRequest(DateOnly From, DateOnly To);

/// <param name="OpenAttempts">The attempts that wait for the Accountant, from any day.</param>
/// <param name="Rows">Settlements and recorded payments of the days, side by side.</param>
public sealed record ReconciliationReportDto(
    DateOnly From, DateOnly To, IReadOnlyList<OpenAttemptDto> OpenAttempts, IReadOnlyList<ReconciliationRowDto> Rows, bool CanManage, bool CanExport)
{
    public int Differences => Rows.Count(r => r.State != "Same amount");
}

/// <param name="Status">Mismatch or Unconfirmed.</param>
public sealed record OpenAttemptDto(int Id, string OrderNo, string StudentId, string Name, string Status, decimal Amount, decimal? Received, string? TransactionId, DateTimeOffset StartedAt);

/// <param name="Settled">What the gateway paid out for the transaction, less what it took back; null when no settlement names it.</param>
/// <param name="Recorded">The payment in the ledger, less what was refunded through the gateway; null when there is none.</param>
/// <param name="State">Same amount, Other amount, Not recorded or Not settled.</param>
public sealed record ReconciliationRowDto(
    string TransactionId, DateOnly? SettledOn, decimal? Settled, DateOnly? PaidOn, decimal? Recorded, string? StudentId, string? ReceiptNo, string State);

/// <summary>Money of a settlement that no payment names, with the attempts it may belong to: the same amount first, then the newest.</summary>
public sealed record SettledMoneyDto(string TransactionId, DateOnly SettledOn, decimal Amount, IReadOnlyList<OpenAttemptDto> Attempts);

/// <summary>One open attempt with what the Accountant can do about it.</summary>
/// <param name="Dues">The dues that are open now.</param>
/// <param name="Chosen">What the student wanted to pay.</param>
public sealed record AttemptDetailsDto(OpenAttemptDto Attempt, IReadOnlyList<DueDto> Dues, IReadOnlyList<int> Chosen, string RowVersion);

/// <summary>Ends a mismatch, or an unconfirmed payment that a settlement line proves, with a payment.</summary>
/// <param name="TransactionId">Of the settlement line, for an unconfirmed payment.</param>
/// <param name="DueIds">Dues of exactly the amount that arrived, or none: then the money is a credit, to be returned.</param>
public sealed record RecordAttemptRequest(int AttemptId, string RowVersion, string? TransactionId, IReadOnlyList<int> DueIds, string Note);

/// <param name="Added">New lines; lines that were imported before are left out.</param>
/// <param name="Problems">Empty when the file was imported; otherwise nothing of it was.</param>
public sealed record SettlementImportDto(int Added, int KnownBefore, IReadOnlyList<SettlementProblemDto> Problems);

public sealed record SettlementProblemDto(int RowNo, string Column, string? Value, string Message);
