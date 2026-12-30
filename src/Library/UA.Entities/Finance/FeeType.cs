using UA.Entities.Common;
using UA.Entities.Finance.Enums;

namespace UA.Entities.Finance;

/// <summary>The kinds of fee. (FR-FIN-01, FR-FIN-10, FR-FIN-14, BR-37)</summary>
public class FeeType : AuditableEntity
{
    /// <summary>Fixed; the code of the software uses it.</summary>
    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    /// <summary>
    /// PerSemester, PerCourse, PerApplication, PerRequest, PerEvent (once for what caused it, such as a fine)
    /// </summary>
    public FeeChargeUnit ChargeUnit { get; set; }

    /// <summary>
    /// Calendar days from the cause to the due date. Null: the date comes from the calendar (SR-05) or, for the admission
    /// fee, from the circular.
    /// </summary>
    public short? DueDays { get; set; }

    /// <summary>
    /// 1: when the due date passes unpaid, the request and its due are cancelled instead of becoming overdue (open point
    /// 4)
    /// </summary>
    public bool LapsesUnpaid { get; set; }

    /// <summary>Default 1.</summary>
    public bool IsActive { get; set; } = true;

    public ICollection<FeeRate> Rates { get; } = [];
}
