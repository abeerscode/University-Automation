using System.Net.Mail;
using System.Text.RegularExpressions;

namespace UA.Facade.Rules.Common;

/// <summary>The form of an email address and a mobile number that a message can be sent to. The forms of the site check the same.</summary>
public static partial class ContactFormat
{
    /// <summary>sec.UserAccount.Email.</summary>
    private const int MaxEmail = 256;

    /// <summary>Returns the reason to refuse, or null.</summary>
    public static string? FindEmailProblem(string email) =>
        email.Length <= MaxEmail && !email.Contains(' ') && MailAddress.TryCreate(email, out var address) && address.Address == email
            ? null
            : "This is not an email address. Write it like name@example.com.";

    /// <summary>Returns the reason to refuse, or null.</summary>
    public static string? FindMobileProblem(string mobile) =>
        Mobile().IsMatch(mobile) ? null : "This is not a mobile number. Use digits only, for example 01712345678.";

    [GeneratedRegex(@"^\+?[0-9]{8,19}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Mobile();
}
