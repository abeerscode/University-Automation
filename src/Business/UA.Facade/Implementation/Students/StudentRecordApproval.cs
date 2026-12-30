using UA.DataAccess.Interface.Common;
using UA.Entities.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Students;

/// <summary>The record that changes.</summary>
/// <param name="IsMigrated">Only a migrated student may have gaps, which are filled without an approval.</param>
internal sealed record ChangedRecord(string StudentId, bool IsMigrated, int DepartmentId);

/// <summary>FR-STU-16, BR-41: the paper approval behind every change of a student record by an office.</summary>
internal sealed class StudentRecordApproval(
    IRepository<StudentRecordChange> changes, IApprovalReferenceService approvals, AuditContext auditContext)
{
    /// <summary>Keeps the approval with the change, in the same save. Refuses a change that needs one and has none.</summary>
    public async Task ApproveAsync(
        ChangedRecord record, string? approvalReferenceNo, string? reason, IReadOnlyList<RecordValue> values, CancellationToken cancellationToken)
    {
        if (StudentRecordRule.FindEmptiedProblem(values) is { } emptied)
            throw Refuse(emptied);
        if (string.IsNullOrWhiteSpace(approvalReferenceNo))
        {
            if (StudentRecordRule.NeedsApproval(values, record.IsMigrated))
                throw Refuse("A change of the student record needs a paper approval. Record it under Approval records (type RECO), and enter its reference number and the reason here.");
            return;
        }
        if (!values.Any(v => v.IsChanged))
            throw Refuse("Nothing is changed, so the approval cannot be used. Change the value first.");
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason of the change is missing. Enter it.");
        if (reason.Trim().Length > 500)
            throw Refuse("The reason of the change is too long. Use at most 500 characters.");

        var referenceNo = approvalReferenceNo.Trim();
        auditContext.Summary = ApprovedValues.SummaryFor(referenceNo);
        await changes.AddAsync(new StudentRecordChange
        {
            StudentId = record.StudentId, Reason = reason.Trim(),
            ApprovalRecordId = await approvals.RequireAsync(
                referenceNo, ApprovalTypeCodes.StudentRecordChange, record.DepartmentId, cancellationToken: cancellationToken)
        }, cancellationToken);
    }

    private static BusinessRuleException Refuse(string message) => new(StudentRecordRule.RuleId, message);
}
