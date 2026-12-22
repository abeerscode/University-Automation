using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A day of the week without classes or office work. (BR-09, BR-24, BR-36, FR-ACA-05)</summary>
public class WeeklyHoliday : AuditableEntity
{
    public DayOfWeek DayOfWeek { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    /// <summary>The last day it holds; null while it has no end.</summary>
    public DateOnly? EffectiveTo { get; set; }
}
