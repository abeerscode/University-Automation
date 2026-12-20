namespace UA.Web.UI.Models;

/// <summary>One line of a history (UI-60): when, who, what, old value and new value.</summary>
public sealed record HistoryRowViewModel(DateTimeOffset When, string Who, string What, string? OldValue, string? NewValue);
