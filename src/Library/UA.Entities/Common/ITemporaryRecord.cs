namespace UA.Entities.Common;

/// <summary>
/// Marks a table whose rows are deleted under a retention rule (Section 11.3). Every other table is protected:
/// its rows are never deleted (BR-42).
/// </summary>
public interface ITemporaryRecord;
