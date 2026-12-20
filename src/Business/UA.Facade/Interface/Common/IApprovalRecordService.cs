using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.Interface.Common;

/// <summary>
/// The decisions taken on paper (BR-41, SR-14, FR-SEC-09). A department role sees and records only the decisions of its own
/// department. A record is never edited: a correction is a new record that refers to the wrong one.
/// </summary>
public interface IApprovalRecordService
{
    Task<PagedResult<ApprovalListItemDto>> SearchAsync(ApprovalSearchRequest request, CancellationToken cancellationToken = default);

    Task<ApprovalDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<ApprovalChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default);

    /// <returns>The ID of the record.</returns>
    Task<int> RecordAsync(ApprovalRequest request, CancellationToken cancellationToken = default);

    /// <summary>Replaces a wrong record. Without a new scan the copy of the old record stays with the new one.</summary>
    /// <returns>The ID of the new record.</returns>
    Task<int> CorrectAsync(int id, string reason, ApprovalRequest request, CancellationToken cancellationToken = default);

    /// <summary>The scanned copy. Opening it is logged.</summary>
    Task<FileDownload> OpenScanAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>Lets a service of the Facade require the paper decision behind an action (BR-41).</summary>
internal interface IApprovalReferenceService
{
    /// <summary>Returns the ID of the current record with this number and type that covers the department.</summary>
    /// <param name="referenceNo">As the user typed it.</param>
    /// <param name="typeCode">A constant of <see cref="Framework.Constants.ApprovalTypeCodes"/>.</param>
    /// <param name="departmentId">The department of the action; null when it is for the whole university (Q-11).</param>
    /// <param name="bodyCode">The only body that may decide this; null when the rule names none.</param>
    /// <param name="cancellationToken">Ends the query.</param>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">There is no such record.</exception>
    Task<int> RequireAsync(
        string referenceNo, string typeCode, int? departmentId, string? bodyCode = null, CancellationToken cancellationToken = default);
}
