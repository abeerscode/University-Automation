using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Framework.Common;

namespace UA.Facade.Interface.Finance;

/// <summary>The ledgers of the students, for the Accountant (FR-FIN-06 to FR-FIN-11, UR-35, UR-36).</summary>
public interface ILedgerService
{
    Task<PagedResult<LedgerListItemDto>> SearchAsync(LedgerSearchRequest request, CancellationToken cancellationToken = default);

    Task<LedgerDto> GetAsync(string studentId, CancellationToken cancellationToken = default);

    /// <summary>Records money that the student paid in at the bank booth. Returns the receipt and what the money did not cover.</summary>
    Task<DepositResultDto> RecordDepositAsync(BankDepositRequest request, CancellationToken cancellationToken = default);

    /// <summary>Pays an open due out of the credit of a payment.</summary>
    Task UseCreditAsync(string studentId, string rowVersion, int paymentId, int dueId, CancellationToken cancellationToken = default);

    /// <summary>Takes a wrong bank entry back with a reversing line.</summary>
    Task ReverseAsync(ReversePaymentRequest request, CancellationToken cancellationToken = default);

    Task<FileDownload> GetReceiptAsync(int paymentId, CancellationToken cancellationToken = default);
}

/// <summary>The own dues, payments and receipts of the signed-in student (UR-12). It needs no permission: the person decides the ledger.</summary>
public interface IMyFeesService
{
    /// <summary>Null when the person is no student.</summary>
    Task<LedgerDto?> GetAsync(CancellationToken cancellationToken = default);

    Task<FileDownload> GetReceiptAsync(int paymentId, CancellationToken cancellationToken = default);
}

/// <summary>Money that goes back to a person (FR-FIN-12, BR-40).</summary>
public interface IRefundService
{
    Task<RefundListDto> ListAsync(string? status, int pageNumber, CancellationToken cancellationToken = default);

    Task<RefundDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task RecordAsync(RefundRequest request, CancellationToken cancellationToken = default);

    /// <summary>The bank or the gateway has made the transfer.</summary>
    Task CompleteAsync(int id, string transferReference, DateOnly refundedOn, CancellationToken cancellationToken = default);

    /// <summary>The transfer could not be made: the money is a credit again.</summary>
    Task CancelAsync(int id, string reason, CancellationToken cancellationToken = default);
}

/// <summary>Full and half free-studentships (FR-FIN-15, BR-40).</summary>
public interface IWaiverService
{
    /// <summary>The semesters for which one can be recorded: the present one and those to come.</summary>
    Task<IReadOnlyList<WaiverTermDto>> GetTermsAsync(CancellationToken cancellationToken = default);

    Task RecordAsync(WaiverRequest request, CancellationToken cancellationToken = default);

    Task RevokeAsync(RevokeWaiverRequest request, CancellationToken cancellationToken = default);
}
