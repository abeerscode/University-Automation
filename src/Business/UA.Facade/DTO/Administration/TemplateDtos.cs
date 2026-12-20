namespace UA.Facade.DTO.Administration;

/// <param name="ModuleCode">The module that raises the event.</param>
/// <param name="Templates">One for each channel.</param>
public sealed record TemplateEventDto(string ModuleCode, string Name, IReadOnlyList<TemplateListItemDto> Templates);

/// <param name="Channel">InApp, Email or Sms.</param>
public sealed record TemplateListItemDto(int Id, string Channel, bool IsEnabled);

/// <param name="Subject">Null for SMS.</param>
/// <param name="Placeholders">The names that the text may use.</param>
/// <param name="RowVersion">A change names it, so that two windows do not overwrite each other.</param>
public sealed record TemplateDto(
    int Id, string EventName, string Channel, string? Subject, string Body, bool IsEnabled, IReadOnlyList<string> Placeholders, string RowVersion);

public sealed record SaveTemplateRequest(int Id, string RowVersion, string? Subject, string Body, bool IsEnabled);
