using System.Text.RegularExpressions;

namespace UA.Facade.Rules.Common;

/// <summary>Fills the placeholders of a notification template, written <c>{{Name}}</c> (SR-16).</summary>
public static partial class MessageTemplate
{
    /// <summary>Replaces each placeholder that has a value and leaves the others. Values are never expanded again.</summary>
    public static string Render(string template, IReadOnlyDictionary<string, string> values) =>
        Placeholder().Replace(template, match => values.GetValueOrDefault(match.Groups[1].Value, match.Value));

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Placeholder();
}
