using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Finance;

/// <summary>
/// The amount of a fee, with the department, the batches and the semester from which it applies. (FR-FIN-01, FR-FIN-02,
/// BR-37, SR-03, Q-03)
/// </summary>
public class FeeRate : AuditableEntity
{
    public int FeeTypeId { get; set; }

    public FeeType FeeType { get; set; } = null!;

    /// <summary>Null only for the application fee, which is per admission unit; ADM1 adds the unit.</summary>
    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    /// <summary>
    /// Theory, Sessional, ProjectThesis, Internship, VivaVoce: a part of the examination fee that is charged per course
    /// of this type (open point 2). Null: one amount.
    /// </summary>
    public CourseType? CourseType { get; set; }

    /// <summary>The first batch it is for; it holds for later batches until one has its own rate.</summary>
    public short FromAdmissionYear { get; set; }

    /// <summary>1 January or 1 July: the first day of the semester from which it applies.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>0 is allowed: no fee.</summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// 1: an amount for development and testing (Q-03). The fee page shows it, and the go-live check refuses it.
    /// </summary>
    public bool IsProvisional { get; set; }

    /// <summary>Type FEE, of the Syndicate; required unless provisional.</summary>
    public int? ApprovalRecordId { get; set; }

    public ApprovalRecord? ApprovalRecord { get; set; }

    /// <summary>1, 2, 3 ... for the same fee, department, course type, year and date.</summary>
    public int VersionNo { get; set; }

    /// <summary>The wrong or provisional rate that this one replaces.</summary>
    public int? SupersedesId { get; set; }

    public FeeRate? Supersedes { get; set; }

    /// <summary>0 once replaced. Denormalized: needed for the filtered unique index (versioning pattern)</summary>
    public bool IsCurrent { get; set; } = true;
}
