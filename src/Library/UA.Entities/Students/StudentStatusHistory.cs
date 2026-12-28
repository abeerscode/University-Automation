using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Students.Enums;

namespace UA.Entities.Students;

/// <summary>A change of the status of a student. Never changed or deleted. (FR-STU-03, FR-STU-04, BR-41, BR-42, BR-44)</summary>
public class StudentStatusHistory : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>Null for the first row, made with the student.</summary>
    public StudentStatus? OldStatus { get; set; }

    public StudentStatus NewStatus { get; set; }

    public DateOnly EffectiveDate { get; set; }

    public string? Reason { get; set; }

    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>The last day of a suspension.</summary>
    public DateOnly? SuspendedUntil { get; set; }

    /// <summary>The calendar year of the expected return semester, for AwaitingReadmission and Suspended (FR-STU-04).</summary>
    public short? ReturnYear { get; set; }

    /// <summary>1 or 2.</summary>
    public byte? ReturnSemester { get; set; }

    /// <summary>The row with a wrong date, return semester or end of suspension that this one replaces.</summary>
    public int? CorrectsId { get; set; }

    public StudentStatusHistory? Corrects { get; set; }

    /// <summary>The wrong row that this one takes back, with its two statuses the other way round (BR-42).</summary>
    public int? ReversesId { get; set; }

    public StudentStatusHistory? Reverses { get; set; }
}
