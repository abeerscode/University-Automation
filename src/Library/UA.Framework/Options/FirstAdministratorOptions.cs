namespace UA.Framework.Options;

/// <summary>
/// The account made on first start, when no System Administrator exists. Set it through environment variables
/// (<c>FirstAdministrator__UserName</c> and so on), never in a file of the repository.
/// </summary>
public sealed class FirstAdministratorOptions
{
    public const string SectionName = "FirstAdministrator";

    public string? UserName { get; set; }

    public string? DisplayName { get; set; }

    public string? Email { get; set; }

    public string? Password { get; set; }
}
