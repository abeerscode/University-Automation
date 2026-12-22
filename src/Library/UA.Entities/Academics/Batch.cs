using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The students admitted to a program in one intake. (FR-ACA-06, BR-02, BR-03, BR-05, FR-SEC-14, FR-SEC-16)</summary>
public class Batch : AuditableEntity
{
    /// <summary>Also follows from the curriculum version; needed for the unique intake (BR-03).</summary>
    public int ProgramId { get; set; }

    public Program Program { get; set; } = null!;

    public short AdmissionYear { get; set; }

    /// <summary>1 = January; the intake digit of the student ID (BR-04).</summary>
    public byte IntakeNo { get; set; } = 1;

    /// <summary>The Approved version in force at admission, of the same program; never changes.</summary>
    public int CurriculumVersionId { get; set; }

    public CurriculumVersion CurriculumVersion { get; set; } = null!;

    /// <summary>The parameter ADM.SeatsPerIntake as it was when the batch was made (SR-03).</summary>
    public short Seats { get; set; }

    /// <summary>Set when the records of a graduated batch are archived (FR-SEC-16).</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    public ICollection<Section> Sections { get; } = [];
}
