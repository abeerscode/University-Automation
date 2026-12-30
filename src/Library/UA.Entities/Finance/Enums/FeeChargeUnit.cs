namespace UA.Entities.Finance.Enums;

/// <summary>What a fee is charged for. PerEvent: once for what caused it, such as a fine.</summary>
public enum FeeChargeUnit
{
    PerSemester,
    PerCourse,
    PerApplication,
    PerRequest,
    PerEvent
}
