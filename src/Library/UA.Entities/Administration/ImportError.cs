using UA.Entities.Common;

namespace UA.Entities.Administration;

/// <summary>The error report of an import. (SR-18, SR-24)</summary>
public class ImportError : EntityBase
{
    public int ImportBatchId { get; set; }

    public ImportBatch ImportBatch { get; set; } = null!;

    public int RowNo { get; set; }

    public string? ColumnName { get; set; }

    public string? RejectedValue { get; set; }

    public string Message { get; set; } = "";
}
