using UA.Facade.DTO.Common;

namespace UA.Web.UI.Models;

/// <summary>The part of a dashboard that counts students (UI-30, UI-31).</summary>
/// <param name="ToDo">Shown next to the table (UI-26); null when another part shows it, or when there is none.</param>
public sealed record StudentCountsViewModel(string Title, StudentCountsDto Counts, bool IsByBatch, DashboardToDoDto? ToDo);
