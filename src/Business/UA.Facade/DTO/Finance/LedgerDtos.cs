using UA.Framework.Common;

namespace UA.Facade.DTO.Finance;

/// <param name="Text">A student ID or a part of the name.</param>
/// <param name="OnlyWithCredit">Only students with money that settles nothing (FIN1, open point 5).</param>
public sealed record LedgerSearchRequest(string? Text, int? DepartmentId, bool OnlyWithCredit, int PageNumber);

/// <param name="Balance">Above 0 is owed, below 0 is a credit.</param>
public sealed record LedgerListItemDto(string StudentId, string Name, string ProgramCode, int AdmissionYear, string SectionName, string Status, decimal Balance);

/// <summary>What a student owes and paid, for the Accountant and for the student (FR-FIN-09, UR-12).</summary>
/// <param name="CanManage">The rights of the Accountant; all false on the student's own page.</param>
public sealed record LedgerDto(
    int AccountId, string StudentId, string Name, string ProgramCode, int AdmissionYear, string SectionName, string Status, decimal Balance, decimal Overdue,
    IReadOnlyList<DueDto> OpenDues, IReadOnlyList<PaymentDto> Payments, IReadOnlyList<WaiverDto> Waivers, IReadOnlyList<RefundDto> Refunds,
    IReadOnlyList<LedgerLineDto> Lines, LedgerRightsDto Rights, string RowVersion)
{
    public decimal Credit => Payments.Sum(p => p.Credit);
}

public sealed record LedgerRightsDto(bool MayRecordDeposit, bool MayReverse, bool MayRefund, bool MayWaive)
{
    public static LedgerRightsDto None { get; } = new(false, false, false, false);
}

public sealed record DueDto(int Id, string Description, string? Semester, decimal Amount, decimal Waived, decimal ToPay, DateOnly DueDate, bool IsOverdue);

/// <param name="Channel">Online or BankBooth.</param>
/// <param name="Source">The bank slip number or the transaction ID.</param>
/// <param name="Paid">What it settled.</param>
public sealed record PaymentDto(
    int Id, string ReceiptNo, string Channel, string? Source, decimal Amount, DateOnly PaidOn, IReadOnlyList<PaidDueDto> Paid, decimal Credit, DateTimeOffset? ReversedAt,
    string? ReversalReason, bool CanReverse);

public sealed record PaidDueDto(int DueId, string Description, decimal Amount, DateOnly DueDate, bool CanCancel);

public sealed record WaiverDto(int Id, string Semester, string Share, decimal? Amount, string ApprovalReference, DateTimeOffset? RevokedAt, string? RevocationReason);

/// <param name="AccountReference">Where the money goes; null for everybody but the Accountant.</param>
public sealed record RefundDto(
    int Id, string StudentId, string Name, string ReceiptNo, decimal Amount, string Reason, string Method, string? AccountReference, string ApprovalReference, string Status,
    string? TransferReference, DateOnly? RefundedOn, string? CancellationReason, DateTimeOffset RecordedAt);

/// <param name="Text">What the line is about.</param>
/// <param name="Balance">After this line.</param>
public sealed record LedgerLineDto(DateOnly Date, string EntryType, string Text, string? Reason, decimal Amount, decimal Balance);

/// <param name="DueIds">The dues that the deposit is for.</param>
public sealed record BankDepositRequest(string StudentId, string RowVersion, string BankSlipNumber, decimal Amount, DateOnly PaidOn, IReadOnlyList<int> DueIds);

/// <param name="Credit">What is left of the money.</param>
/// <param name="StillOpen">How many of the chosen dues the money did not cover.</param>
public sealed record DepositResultDto(string ReceiptNo, decimal Credit, int StillOpen);

/// <param name="NewDueDate">Needed when the date of a due that opens again has passed.</param>
public sealed record ReversePaymentRequest(string StudentId, string RowVersion, int PaymentId, string Reason, DateOnly? NewDueDate);

/// <summary>A refund out of the credit of a payment, or of a due that is cancelled in the same step (FR-FIN-12).</summary>
/// <param name="CancelDueId">The paid due to cancel first; null to return a credit that is there.</param>
/// <param name="Method">BankTransfer, MobileBanking, Cheque or Gateway.</param>
public sealed record RefundRequest(
    string StudentId, string RowVersion, int PaymentId, int? CancelDueId, decimal Amount, string Reason, string Method, string AccountReference, string ApprovalReference);

/// <param name="Share">Full or Half.</param>
public sealed record WaiverRequest(string StudentId, string RowVersion, int TermId, string Share, string ApprovalReference);

/// <param name="ApprovalReference">Of the new decision; empty when the entry was a mistake.</param>
public sealed record RevokeWaiverRequest(string StudentId, string RowVersion, int WaiverId, string Reason, string? ApprovalReference, DateOnly? NewDueDate);

/// <summary>A semester that can be chosen for a free-studentship.</summary>
public sealed record WaiverTermDto(int TermId, int CalendarYear, int SemesterNo);

/// <summary>Everything the printed receipt shows (FR-FIN-07).</summary>
/// <param name="IsVoid">The payment was reversed.</param>
public sealed record ReceiptDto(
    string ReceiptNo, DateOnly PaidOn, string PayerName, string PayerReference, string Channel, string? Source, IReadOnlyList<ReceiptLineDto> Lines, decimal Total, bool IsVoid);

public sealed record ReceiptLineDto(string Description, decimal Amount);

public sealed record RefundListDto(PagedResult<RefundDto> Page, int Pending);
