namespace UA.Facade.DTO.Administration;

/// <param name="From">First day; null for no limit.</param>
/// <param name="To">Last day; null for no limit.</param>
/// <param name="ModuleCode">A module code; null for all.</param>
/// <param name="Person">Part of the user name or name of who acted.</param>
/// <param name="EntityName">The record type, for example "sec.UserRole".</param>
/// <param name="EntityKey">The ID of the record.</param>
/// <param name="PageNumber">1 for the first page.</param>
/// <param name="ChangesOnly">Leaves out what was only read (UI-34).</param>
public sealed record AuditSearchRequest(
    DateOnly? From, DateOnly? To, string? ModuleCode, string? Person, string? EntityName, string? EntityKey, int PageNumber,
    bool ChangesOnly = false);

/// <param name="Who">The person, or "System" for a scheduled job.</param>
/// <param name="ActingFor">The role held through an acting appointment, when the action needed it (FR-SEC-05).</param>
public sealed record AuditListItemDto(
    int Id, DateTimeOffset OccurredAt, string Who, string? ActingFor, string ModuleCode, string Action,
    string EntityName, string? EntityKey, string? Summary);

public sealed record AuditDetailsDto(AuditListItemDto Entry, string? SourceAddress, IReadOnlyList<AuditChangeDto> Changes);

public sealed record AuditChangeDto(string FieldName, string? OldValue, string? NewValue);
