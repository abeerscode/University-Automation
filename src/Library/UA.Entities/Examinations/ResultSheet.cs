using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>
/// The results of one committee in one event, from the computation to the publication. (FR-EXM-15, FR-EXM-16, BR-32,
/// BR-43)
/// </summary>
public class ResultSheet : AuditableEntity
{
    public int ExamEventId { get; set; }

    public ExamEvent ExamEvent { get; set; } = null!;

    public int ExamCommitteeId { get; set; }

    public ExamCommittee ExamCommittee { get; set; } = null!;

    /// <summary>Open, Tabulation, Submitted, Published.</summary>
    public ResultSheetStatus Status { get; set; }

    /// <summary>Default 1; goes up when marks change during the tabulation, and both tabulators confirm again.</summary>
    public int RoundNo { get; set; } = 1;

    /// <summary>The committee chairman.</summary>
    public int? SubmittedBy { get; set; }

    public UserAccount? SubmittedByUser { get; set; }

    /// <summary>Against EXM.ResultSubmissionDays.</summary>
    public DateTimeOffset? SubmittedAt { get; set; }

    /// <summary>Why the Controller sent the last submission back.</summary>
    public string? ReturnReason { get; set; }

    /// <summary>The Controller.</summary>
    public int? PublishedBy { get; set; }

    public UserAccount? PublishedByUser { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }

    public ICollection<TabulationCheck> Checks { get; } = [];

    public ICollection<MarkQuery> Queries { get; } = [];

    public ICollection<CourseResult> CourseResults { get; } = [];
}
