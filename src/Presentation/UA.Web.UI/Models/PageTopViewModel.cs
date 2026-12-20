namespace UA.Web.UI.Models;

/// <summary>
/// The top of a portal page (UI-15): the gray path, the title in bold and the main button on the right, which moves under
/// the title on a phone. The path always starts with Home, the dashboard.
/// </summary>
/// <param name="Title">The title of the page, also the last step of the path.</param>
public sealed record PageTopViewModel(string Title)
{
    public List<PathLink> Path { get; } = [];

    /// <summary>The text of the main button, for example "New user". No button when null.</summary>
    public string? ButtonText { get; init; }

    public string? ButtonUrl { get; init; }

    /// <summary>Adds a step between Home and the page.</summary>
    public PageTopViewModel Under(string text, string? url)
    {
        Path.Add(new PathLink(text, url));
        return this;
    }
}

/// <param name="Url">Null for a step that is not a page.</param>
public sealed record PathLink(string Text, string? Url);
