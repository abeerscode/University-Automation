namespace UA.Web.UI.Models;

/// <summary>One step of a long form (UI-55). The steps are numbered in their order.</summary>
/// <param name="Url">Null for a step that cannot be opened yet.</param>
public sealed record StepViewModel(string Text, string? Url, bool IsCurrent);
