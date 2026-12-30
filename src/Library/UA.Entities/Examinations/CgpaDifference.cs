using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Students;

namespace UA.Entities.Examinations;

/// <summary>
/// A migrated CGPA that differs from the official tabulation, and how the Controller settled it. (FR-SEC-14 (IMPORT-3))
/// </summary>
public class CgpaDifference : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public int ImportBatchId { get; set; }

    public ImportBatch ImportBatch { get; set; } = null!;

    /// <summary>The migrated row with the CGPA that the system computed.</summary>
    public int SemesterResultId { get; set; }

    public SemesterResult SemesterResult { get; set; } = null!;

    /// <summary>As in the old tabulation.</summary>
    public decimal OfficialCgpa { get; set; }

    /// <summary>Denormalized: as found on the day of the import, because a later correction changes the row.</summary>
    public decimal ComputedCgpa { get; set; }

    /// <summary>The Controller.</summary>
    public int? SettledBy { get; set; }

    public UserAccount? SettledByUser { get; set; }

    /// <summary>Null: open.</summary>
    public DateTimeOffset? SettledAt { get; set; }

    /// <summary>What was wrong and what was done.</summary>
    public string? SettlementNote { get; set; }
}
