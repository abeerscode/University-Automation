namespace UA.Facade.DTO.Examinations;

/// <param name="Type">A value of <c>MarkComponentType</c>.</param>
public sealed record MarkSchemePartDto(string Type, decimal MaxMarks);

/// <param name="Upcoming">The parts from the next semester on, when a change is planned.</param>
public sealed record MarkSchemeListItemDto(
    int Id, string DepartmentName, string CourseType, string Name, bool IsActive, IReadOnlyList<MarkSchemePartDto> InForce,
    IReadOnlyList<MarkSchemePartDto>? Upcoming);

/// <param name="AllowedParts">The parts that a course of this type can have.</param>
/// <param name="CanChangeParts">False when the course type has only one part, which then has all the marks.</param>
/// <param name="ChangeAppliesFrom">The first day of a change made today.</param>
/// <param name="Versions">Newest first.</param>
public sealed record MarkSchemeDetailsDto(
    int Id, string DepartmentName, string CourseType, string Name, bool IsActive, string RowVersion, IReadOnlyList<string> AllowedParts,
    bool CanChangeParts, DateOnly ChangeAppliesFrom, IReadOnlyList<MarkSchemeVersionDto> Versions);

/// <param name="State">Upcoming, In force, Past or Replaced.</param>
public sealed record MarkSchemeVersionDto(
    int VersionNo, DateOnly EffectiveFrom, string State, IReadOnlyList<MarkSchemePartDto> Parts, string ChangedBy, DateTimeOffset ChangedAt,
    string? Reason, string? ReferenceNo);

/// <summary>A department whose schemes the user keeps.</summary>
public sealed record MarkSchemeDepartmentDto(int Id, string Name);

/// <param name="ReferenceNo">The paper decision, where there is one.</param>
public sealed record AddMarkSchemeRequest(
    int DepartmentId, string CourseType, string Name, IReadOnlyList<MarkSchemePartDto> Parts, string? ReferenceNo, string? Reason);

/// <param name="LastVersionNo">The newest version that the user saw, so that two people do not overwrite each other.</param>
public sealed record ChangeMarkSchemeRequest(
    int Id, int LastVersionNo, IReadOnlyList<MarkSchemePartDto> Parts, string? ReferenceNo, string? Reason);

/// <summary>The name of a scheme, and whether new curricula may use it.</summary>
public sealed record SaveMarkSchemeRequest(int Id, string RowVersion, string Name, bool IsActive);
