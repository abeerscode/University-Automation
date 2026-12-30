using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Framework.Security;

namespace UA.Facade.Rules.Students;

/// <summary>One changed value of the record. <paramref name="Of"/> names the part, for example "HSC, Physics"; null for the student.</summary>
public sealed record ApprovedValue(string? Of, string Field, string? Old, string? New);

/// <summary>
/// UI-60: what an approved change of the student record changed. The values are kept only in the audit log (STU1), in the entries
/// that were saved together with the change.
/// </summary>
public static class ApprovedValues
{
    /// <summary>The email of a student is that of the account (STU1, open point 10).</summary>
    public const string AccountTable = "sec.UserAccount";

    private const string AFile = "A file";

    /// <summary>The entries of one save get their time one after the other, so the second can turn between them.</summary>
    private static readonly TimeSpan SaveTakesAtMost = TimeSpan.FromSeconds(2);

    /// <summary>These only link the rows or are named by <see cref="ApprovedValue.Of"/>.</summary>
    private static readonly HashSet<string> Links =
    [
        nameof(StudentPriorExam.StudentId), nameof(StudentPriorExam.ExamLevel), nameof(StudentPriorExamSubject.StudentPriorExamId), nameof(StudentDocument.UploadedDocumentId)
    ];

    /// <summary>The text on every audit entry of an approved change.</summary>
    public static string SummaryFor(string referenceNo) => $"On the approval {referenceNo}";

    /// <param name="change">The entry of the change itself.</param>
    /// <param name="other">An entry of the same student.</param>
    public static bool AreOfOneSave(AuditEntry change, AuditEntry other) =>
        change.Summary is not null && change.Summary == other.Summary && change.UserAccountId == other.UserAccountId
        && (change.OccurredAt - other.OccurredAt).Duration() <= SaveTakesAtMost;

    /// <param name="entry">With its changed fields.</param>
    /// <param name="of">The part of the record; null for the student.</param>
    public static IEnumerable<ApprovedValue> Read(AuditEntry entry, string? of)
    {
        foreach (var field in entry.Changes.Where(c => IsChanged(c) && !Links.Contains(c.FieldName)))
        {
            if (entry.EntityName == AccountTable && field.FieldName != nameof(UserAccount.Email))
                continue; // the name is shown with the student, and the rest is not of the record
            if (field.FieldName == nameof(StudentDocument.IsActive))
            {
                if (entry.Action == AuditAction.Updated)
                    yield return new ApprovedValue(of, "OnTheRecord", YesOrNo(field.OldValue), YesOrNo(field.NewValue));
                continue;
            }
            yield return field.FieldName switch
            {
                nameof(Student.PhotoDocumentId) => FileOf("Photo", field),
                nameof(Student.SignatureDocumentId) => FileOf("Signature", field),
                nameof(Student.IdentityNumberCiphertext) => new ApprovedValue(of, "IdentityNumber", field.OldValue, field.NewValue), // the log hides the number
                _ => new ApprovedValue(of, field.FieldName, field.OldValue, field.NewValue)
            };
        }

        ApprovedValue FileOf(string name, AuditEntryChange field) =>
            new(of, name, field.OldValue is null ? null : AFile, field.NewValue is null ? null : field.OldValue is null ? AFile : "Another file");
    }

    /// <summary>The log hides an identity number and an email address, so that both values are the same text.</summary>
    private static bool IsChanged(AuditEntryChange field) => field.OldValue != field.NewValue || field.OldValue == AuditContext.HiddenValue;

    private static string YesOrNo(string? value) => value == bool.TrueString ? "Yes" : "No";
}
