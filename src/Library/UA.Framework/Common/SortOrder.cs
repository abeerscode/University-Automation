namespace UA.Framework.Common;

/// <summary>How a list is sorted (UI-40). A column that the list does not know leaves it in its usual order.</summary>
/// <param name="Column">The name of the column, one of the constants next to the request of the list.</param>
public sealed record SortOrder(string? Column, bool Descending)
{
    /// <summary>The value of "dir" in the address for a descending list.</summary>
    public const string Down = "desc";

    public static SortOrder From(string? column, string? direction) => new(column, direction == Down);
}
