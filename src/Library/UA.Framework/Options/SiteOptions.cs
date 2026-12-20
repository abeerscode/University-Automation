namespace UA.Framework.Options;

/// <summary>Where the site is reached.</summary>
public sealed class SiteOptions
{
    public const string SectionName = "Site";

    /// <summary>
    /// For example "https://uas.example.edu.bd". Links in messages use it, never the address of a request, which a
    /// visitor can forge.
    /// </summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>
    /// The addresses ("10.0.0.5") or networks ("10.0.0.0/24") of the reverse proxies in front of the site. Only they are
    /// believed about the address of a visitor. Empty when there is no proxy.
    /// </summary>
    public IReadOnlyList<string> TrustedProxies { get; set; } = [];
}
