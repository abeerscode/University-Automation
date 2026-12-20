using System.Text.RegularExpressions;
using UA.DataAccess.Data.Seed;

namespace UA.DataAccess.Interface.Common;

/// <summary>The placeholders that the code fills in for each event. The first texts of the events name them all (FR-SEC-15).</summary>
public static partial class NotificationPlaceholders
{
    private static readonly Dictionary<string, IReadOnlyList<string>> ByEvent = NotificationSeed.FirstTexts.ToDictionary(
        row => row.Code, IReadOnlyList<string> (row) => [.. Name().Matches(row.Text).Select(match => match.Groups[1].Value).Append("RecipientName").Distinct()]);

    /// <summary>Empty for an event that does not exist.</summary>
    public static IReadOnlyList<string> For(string eventCode) => ByEvent.GetValueOrDefault(eventCode, []);

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Name();
}
