namespace UA.Web.UI.Models;

/// <summary>
/// The Excel, CSV and PDF buttons of a list (FR-SEC-12, UI-46). They post the filters of the list as it is shown, so the file holds
/// the same rows, without paging. Show them only to a role with the list's export permission.
/// </summary>
/// <param name="Action">The POST action that streams the file.</param>
/// <param name="Filters">The filter values by form field name, as the list applied them.</param>
public sealed record ExportButtonsViewModel(string Action, IReadOnlyDictionary<string, string?> Filters);
