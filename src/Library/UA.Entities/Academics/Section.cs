using UA.Entities.Faculty;
using UA.Entities.Administration;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>A home section of a batch. (FR-ACA-06, BR-03, FR-SEC-14)</summary>
public class Section : AuditableEntity
{
    public int BatchId { get; set; }

    public Batch Batch { get; set; } = null!;

    public string Name { get; set; } = "";

    /// <summary>The parameter ACA.SectionSize as it was when the section was made (SR-03).</summary>
    public short Capacity { get; set; }

    /// <summary>First roll placed here at admission.</summary>
    public short RollFrom { get; set; }

    public short RollTo { get; set; }

    public int? ImportBatchId { get; set; }

    public ImportBatch? ImportBatch { get; set; }

    /// <summary>FAC2: the mentors, one at a time; the current one has no EndedAt.</summary>
    public ICollection<MentorAssignment> Mentors { get; } = [];
}
