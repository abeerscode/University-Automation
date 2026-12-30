using UA.Entities.Common;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>The marks of a student in a mapped question, where the whole mark is not enough. (FR-EXM-28)</summary>
public class OutcomeItemMark : AuditableEntity
{
    /// <summary>An item with a QuestionLabel.</summary>
    public int OutcomeItemId { get; set; }

    public OutcomeItem OutcomeItem { get; set; } = null!;

    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>Never part of a grade (open point 5)</summary>
    public decimal Marks { get; set; }
}
