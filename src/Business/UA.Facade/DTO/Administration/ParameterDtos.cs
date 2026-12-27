namespace UA.Facade.DTO.Administration;

/// <param name="Value">The university value in force today, with its unit.</param>
/// <param name="Notes">What else there is to know, such as a coming change or a department with its own value.</param>
/// <param name="IsPerDepartment">Each department may have its own value, so the details page says whose value to change.</param>
/// <param name="MayEdit">The user holds the role that changes it, for the university or for a department.</param>
public sealed record ParameterListItemDto(
    int Id, string ModuleCode, string Name, string Value, string OwnerRole, IReadOnlyList<string> Notes,
    bool IsPerDepartment, bool MayEdit);

/// <param name="AuthorityBody">The body whose approval a change needs; null when none is needed.</param>
/// <param name="EffectiveFrom">The first day of a change made today.</param>
/// <param name="AppliesFrom">NextSemester, NextBatch or Immediately.</param>
/// <param name="Scopes">The university, and each department when it may have its own value.</param>
public sealed record ParameterDetailsDto(
    int Id, string Code, string Name, string? Unit, string OwnerRole, string? AuthorityBody, string AppliesFrom,
    DateOnly EffectiveFrom, string RequirementId, IReadOnlyList<ParameterScopeDto> Scopes);

/// <param name="DepartmentId">Null for the university.</param>
/// <param name="Value">The value in force today; a department without its own has the university's.</param>
/// <param name="LastVersionNo">0 when there is no version yet. A change names it, so that two people do not overwrite each other.</param>
/// <param name="MayChange">Whether the user holds the role that changes it here.</param>
public sealed record ParameterScopeDto(
    int? DepartmentId, string Name, string Value, bool IsOwnValue, int LastVersionNo, bool MayChange,
    IReadOnlyList<ParameterVersionDto> Versions);

/// <param name="State">In force, Upcoming, Past, or Replaced when a newer version took its place before it started.</param>
public sealed record ParameterVersionDto(
    int VersionNo, string Value, DateOnly EffectiveFrom, string State, string ChangedBy, DateTimeOffset ChangedAt, string? Reason,
    string? ReferenceNo);

/// <param name="DepartmentId">Null changes the value of the university.</param>
/// <param name="LastVersionNo">From <see cref="ParameterScopeDto"/>, as the user saw it.</param>
/// <param name="ReferenceNo">The approval of the authority body, when the parameter has one.</param>
/// <param name="ConfirmedValue">The value that the user confirmed after the warning about an unusually large change (Q-26).</param>
public sealed record ParameterChange(
    int ParameterId, int? DepartmentId, int LastVersionNo, string Value, string? ReferenceNo, string? Reason, string? ConfirmedValue = null);
