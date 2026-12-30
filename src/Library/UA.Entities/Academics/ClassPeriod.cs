using UA.Entities.Academics.Enums;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>One period of a set. (FR-ACA-11, BR-06)</summary>
public class ClassPeriod : AuditableEntity
{
    public int ClassPeriodSetId { get; set; }

    public ClassPeriodSet ClassPeriodSet { get; set; } = null!;

    /// <summary>Theory (60 minutes) or Sessional (90 minutes)</summary>
    public ClassPeriodType PeriodType { get; set; }

    /// <summary>1, 2, 3 ... per type, in the order of the day.</summary>
    public byte PeriodNo { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}
