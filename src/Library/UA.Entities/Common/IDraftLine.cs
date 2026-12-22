namespace UA.Entities.Common;

/// <summary>
/// Marks a line of a curriculum version or an equivalence table. Such a line may be removed while its version or table is
/// still a Draft, because a draft is no history yet (ACA1, the one exception to BR-42). Once approved it is protected.
/// </summary>
public interface IDraftLine;
