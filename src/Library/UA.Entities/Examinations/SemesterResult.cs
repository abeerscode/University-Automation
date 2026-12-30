using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>
/// GPA and CGPA of a student after a semester or event, in versions. (FR-EXM-15, FR-EXM-16, FR-EXM-22, FR-EXM-25, FR-
/// EXM-27, BR-18, BR-23, BR-26)
/// </summary>
public class SemesterResult : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>The publication that made it; null for a migrated one.</summary>
    public int? ResultSheetId { get; set; }

    public ResultSheet? ResultSheet { get; set; }

    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    /// <summary>
    /// Denormalized: the year and semester that the student studied then, because a readmission changes the batch
    /// (BR-24). Null for a student with only retake courses left.
    /// </summary>
    public byte? YearNo { get; set; }

    /// <summary>The same.</summary>
    public byte? SemesterNo { get; set; }

    /// <summary>1: after a special examination.</summary>
    public bool IsSpecial { get; set; }

    /// <summary>
    /// Published, Pending (a course is Withheld, so the points wait), Cancelled (the semester is repeated, BR-24)
    /// </summary>
    public SemesterResultStatus Status { get; set; }

    /// <summary>Publication, Migration, Release, Correction, Retake, Readmission.</summary>
    public SemesterResultCause Cause { get; set; }

    /// <summary>
    /// Denormalized: as published. Null while Pending, and for a student who had only retake courses. An Incomplete
    /// course is left out.
    /// </summary>
    public decimal? Gpa { get; set; }

    /// <summary>Denormalized: as published. Null only while Pending.</summary>
    public decimal? Cgpa { get; set; }

    /// <summary>The credits behind the CGPA.</summary>
    public decimal CreditsCounted { get; set; }

    /// <summary>Passed credits so far.</summary>
    public decimal CreditsEarned { get; set; }

    public int VersionNo { get; set; }

    public int? SupersedesId { get; set; }

    public SemesterResult? Supersedes { get; set; }

    public bool IsCurrent { get; set; } = true;

    /// <summary>Required after version 1: which change caused it.</summary>
    public string? Reason { get; set; }

    public DateTimeOffset PublishedAt { get; set; }

    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }
}
