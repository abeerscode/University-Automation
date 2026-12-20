using System.Text.RegularExpressions;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;

namespace UA.Facade.Rules.Common;

/// <summary>What the System Administrator may write in a notification template (FR-SEC-15).</summary>
public static partial class TemplateRule
{
    /// <summary>Links and codes that open an account. They belong only in the message to the person, never in the portal or a subject.</summary>
    private static readonly Dictionary<string, string> Secrets = new()
    {
        [NotificationEventCodes.PasswordResetRequested] = "Link",
        [NotificationEventCodes.VerificationCode] = "Code"
    };

    /// <summary>Returns what is wrong and how to put it right, or null when the template can be used.</summary>
    /// <param name="eventCode">The event that sends the message.</param>
    /// <param name="channel">The channel of the template.</param>
    /// <param name="subject">Null for SMS.</param>
    /// <param name="body">The text.</param>
    /// <param name="isEnabled">Whether the channel is used for this event.</param>
    /// <param name="known">The placeholders that the event fills in.</param>
    public static string? FindProblem(
        string eventCode, NotificationChannel channel, string? subject, string body, bool isEnabled, IReadOnlyCollection<string> known)
    {
        if (body.Length == 0 || (channel != NotificationChannel.Sms && string.IsNullOrEmpty(subject)))
            return "The message needs a text, and outside SMS also a title. Fill in both.";

        var both = subject + "\n" + body;
        var used = Placeholder().Matches(both).Select(match => match.Groups[1].Value).ToList();
        if (used.Find(name => !known.Contains(name)) is { } unknown)
            return $"This message has no placeholder {Show(unknown)}. Use only those in the list.";
        if (Placeholder().Replace(both, "") is var rest && (rest.Contains("{{", StringComparison.Ordinal) || rest.Contains("}}", StringComparison.Ordinal)))
            return "A placeholder is not written correctly. Write two braces, the name without spaces, and two braces.";
        if (channel == NotificationChannel.Sms && used.Find(name => ResultOrAmount().IsMatch(name)) is { } forbidden)
            return $"Marks, grades and amounts are never sent by SMS (NFR-PRV-04). Remove {Show(forbidden)}.";

        if (!Secrets.TryGetValue(eventCode, out var secret))
            return channel == NotificationChannel.InApp && !isEnabled ? InAppStaysOn : null;
        if (channel == NotificationChannel.InApp)
            return used.Contains(secret) ? $"{Show(secret)} opens the account, so it is not shown in the portal. Remove it." : isEnabled ? null : InAppStaysOn;
        if (subject?.Contains(Show(secret), StringComparison.Ordinal) == true)
            return $"{Show(secret)} opens the account, so it must not stand in the title. Move it to the text.";
        if (!used.Contains(secret))
            return $"Without {Show(secret)} the message is of no use. Add it to the text.";
        if (channel == NotificationChannel.Sms && !isEnabled && eventCode == NotificationEventCodes.VerificationCode)
            return "Without this SMS a person who has only a mobile number cannot sign in or confirm it. Leave it switched on.";
        return channel == NotificationChannel.Email && !isEnabled
            ? "Without this email people cannot set a password or confirm an address. Leave it switched on."
            : null;
    }

    private const string InAppStaysOn = "The message in the portal cannot be switched off (NFR-INT-08). Leave it on.";

    private static string Show(string name) => $"{{{{{name}}}}}";

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex("Mark|Grade|Gpa|Score|Amount|Total|Balance", RegexOptions.IgnoreCase)]
    private static partial Regex ResultOrAmount();
}
