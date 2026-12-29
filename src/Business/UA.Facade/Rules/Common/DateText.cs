using System.Globalization;

namespace UA.Facade.Rules.Common;

/// <summary>A date inside a message, as the pages show it: "21 Dec 2026" (UI-61).</summary>
public static class DateText
{
    public static string Show(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
