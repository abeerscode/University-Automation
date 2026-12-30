using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>
/// The published result of one attempt, in versions. (FR-EXM-16 to FR-EXM-19, FR-EXM-22 to FR-EXM-26, BR-14, BR-17 to
/// BR-20, BR-24, BR-32, BR-35, BR-42, FR-SEC-14)
/// </summary>
public class CourseResult : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>
    /// The course of the **first** attempt. It stays the same for every later attempt, also after a readmission to
    /// another curriculum version.
    /// </summary>
    public int CurriculumCourseId { get; set; }

    public CurriculumCourse CurriculumCourse { get; set; } = null!;

    /// <summary>The semester of the examination.</summary>
    public int AcademicTermId { get; set; }

    public AcademicTerm AcademicTerm { get; set; } = null!;

    /// <summary>1, 2, 3 ... per student and course.</summary>
    public byte AttemptNo { get; set; }

    /// <summary>Regular, Retake, Improvement, Special. Denormalized: a migrated result has no entry.</summary>
    public ExamEntryType EntryType { get; set; }

    /// <summary>Null only for a migrated result.</summary>
    public int? ExamEntryCourseId { get; set; }

    public ExamEntryCourse? ExamEntryCourse { get; set; }

    /// <summary>The same.</summary>
    public int? ResultSheetId { get; set; }

    public ResultSheet? ResultSheet { get; set; }

    /// <summary>1, 2, 3 ... per attempt.</summary>
    public int VersionNo { get; set; }

    /// <summary>The version that this one replaces.</summary>
    public int? SupersedesId { get; set; }

    public CourseResult? Supersedes { get; set; }

    /// <summary>0 once replaced.</summary>
    public bool IsCurrent { get; set; } = true;

    /// <summary>
    /// Publication, Completion, Migration, UnfairMeansReport (withheld until the decision), Release, Correction,
    /// Rescrutiny, UnfairMeans, Readmission.
    /// </summary>
    public CourseResultCause Cause { get; set; }

    /// <summary>Graded, Absent, Expelled, Withheld, Incomplete, Cancelled (FR-EXM-17)</summary>
    public CourseResultStatus Status { get; set; }

    /// <summary>Denormalized: kept as published (BR-18, BR-32)</summary>
    public decimal? TotalMarks { get; set; }

    /// <summary>The same.</summary>
    public string? LetterGrade { get; set; }

    /// <summary>The same.</summary>
    public decimal? GradePoint { get; set; }

    /// <summary>Denormalized: the credits of the course as printed.</summary>
    public decimal Credits { get; set; }

    /// <summary>
    /// Default 0; 1: marked (R) and left out of GPA and CGPA. Denormalized: every GPA and transcript filters on it (FR-
    /// EXM-18)
    /// </summary>
    public bool IsReplaced { get; set; }

    /// <summary>The version used (FR-EXM-26)</summary>
    public int? GradingScaleId { get; set; }

    public GradingScale? GradingScale { get; set; }

    /// <summary>ACA2. The version used (FR-EXM-26)</summary>
    public int? AttendanceScaleId { get; set; }

    public AttendanceScale? AttendanceScale { get; set; }

    /// <summary>Required for every cause except Publication, Completion and Migration.</summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Type CORR, UFM or READ, by the cause; not for UnfairMeansReport, which comes before any decision.
    /// </summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    public DateTimeOffset PublishedAt { get; set; }

    /// <summary>Set for a migrated result.</summary>
    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    public ICollection<CourseResultComponent> Components { get; } = [];
}
