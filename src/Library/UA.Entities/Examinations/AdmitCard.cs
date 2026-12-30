using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>The admit card issued for a form. (FR-EXM-05, FR-EXM-07, BR-33)</summary>
public class AdmitCard : AuditableEntity
{
    public int ExamEntryFormId { get; set; }

    public ExamEntryForm ExamEntryForm { get; set; } = null!;

    /// <summary>Printed on the card and on the attendance sheet.</summary>
    public string CardNo { get; set; } = "";

    /// <summary>When all conditions were met.</summary>
    public DateTimeOffset IssuedAt { get; set; }

    /// <summary>For example a bar, or a payment that was reversed.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    public string? RevocationReason { get; set; }
}
