namespace UA.Facade.Rules.Administration;

/// <summary>
/// The password rule of FR-SEC-01: at least 10 characters, with upper case, lower case and a digit, and not on the
/// common-password list.
/// </summary>
public static class PasswordPolicy
{
    public const int MinimumLength = 10;

    private static readonly Lazy<HashSet<string>> CommonPasswords = new(LoadCommonPasswords);

    /// <summary>Returns what the password lacks, each as a sentence for the user. Empty means it is accepted.</summary>
    public static IReadOnlyList<string> FindProblems(string password)
    {
        var problems = new List<string>();
        if (password.Length < MinimumLength)
            problems.Add($"Use at least {MinimumLength} characters.");
        if (!password.Any(char.IsUpper))
            problems.Add("Add an upper case letter.");
        if (!password.Any(char.IsLower))
            problems.Add("Add a lower case letter.");
        if (!password.Any(char.IsDigit))
            problems.Add("Add a digit.");
        if (CommonPasswords.Value.Contains(password))
            problems.Add("This password is on the list of common passwords. Choose another one.");
        return problems;
    }

    private static HashSet<string> LoadCommonPasswords()
    {
        using var stream = typeof(PasswordPolicy).Assembly.GetManifestResourceStream(typeof(PasswordPolicy), "common-passwords.txt")
            ?? throw new InvalidOperationException("The common-password list is missing from the assembly.");
        using var reader = new StreamReader(stream);
        var passwords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            // "#" starts a comment; a password that starts with it is written "\#".
            if (line.Length > 0 && line[0] != '#')
                passwords.Add(line.StartsWith(@"\#", StringComparison.Ordinal) ? line[1..] : line);
        }

        return passwords;
    }
}
