using UA.Entities.Common;

namespace UA.Entities.Examinations;

/// <summary>The confirmation of one tabulator. (FR-EXM-15, BR-32, BR-43)</summary>
public class TabulationCheck : AuditableEntity
{
    public int ResultSheetId { get; set; }

    public ResultSheet ResultSheet { get; set; } = null!;

    /// <summary>The round that was checked; only confirmations of the current round count.</summary>
    public int RoundNo { get; set; }

    /// <summary>The duty as a tabulator.</summary>
    public int ExamDutyId { get; set; }

    public ExamDuty ExamDuty { get; set; } = null!;

    public DateTimeOffset ConfirmedAt { get; set; }
}
