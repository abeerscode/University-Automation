namespace UA.Framework.Options;

/// <summary>Where the site is reached. Links in messages use it, never the address of a request, which a visitor can forge.</summary>
public sealed class SiteOptions
{
    public const string SectionName = "Site";

    /// <summary>For example "https://uas.example.edu.bd".</summary>
    public string BaseUrl { get; set; } = "";
}
