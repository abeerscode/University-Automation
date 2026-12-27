namespace UA.Facade.DTO.Common;

/// <param name="RowNo">The row as Excel numbers it.</param>
/// <param name="Cells">The values from the first column on, trimmed; empty cells are "".</param>
public sealed record ImportFileRow(int RowNo, IReadOnlyList<string> Cells);
