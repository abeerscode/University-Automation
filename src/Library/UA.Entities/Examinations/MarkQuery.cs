using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;

namespace UA.Entities.Examinations;

/// <summary>A doubt of a tabulator, returned to the person who entered the mark. (FR-EXM-15, Section 12.2)</summary>
public class MarkQuery : AuditableEntity
{
    public int ResultSheetId { get; set; }

    public ResultSheet ResultSheet { get; set; } = null!;

    /// <summary>The tabulator who asks.</summary>
    public int ExamDutyId { get; set; }

    public ExamDuty ExamDuty { get; set; } = null!;

    public int ExamEntryCourseId { get; set; }

    public ExamEntryCourse ExamEntryCourse { get; set; } = null!;

    /// <summary>The values of exm.MarkSchemeComponent.</summary>
    public MarkComponentType ComponentType { get; set; }

    /// <summary>Who entered the mark and may now change it.</summary>
    public int AskedUserId { get; set; }

    public UserAccount AskedUser { get; set; } = null!;

    public string Question { get; set; } = "";

    public string? Answer { get; set; }

    /// <summary>Null: open; an open query stops the submission.</summary>
    public DateTimeOffset? AnsweredAt { get; set; }
}
