namespace UA.Facade.DTO.Examinations;

/// <param name="LowerBound">Included; the grade ends below the next higher bound.</param>
public sealed record GradeLineDto(string Letter, decimal Point, decimal LowerBound);

/// <param name="State">Upcoming, In force, Past or Replaced.</param>
public sealed record GradingScaleVersionDto(
    int VersionNo, DateOnly EffectiveFrom, string State, IReadOnlyList<GradeLineDto> Grades, string By, string? Reason, string? ReferenceNo);

/// <param name="ChangesFrom">The first day of the next semester.</param>
/// <param name="Versions">Newest first.</param>
public sealed record GradingScaleDto(int DepartmentId, string DepartmentName, DateOnly ChangesFrom, IReadOnlyList<GradingScaleVersionDto> Versions);

/// <param name="VersionNo">The newest version that the user saw, so that two people do not overwrite each other.</param>
/// <param name="ReferenceNo">The paper decision, where there is one.</param>
public sealed record ChangeGradingScaleRequest(int DepartmentId, int VersionNo, IReadOnlyList<GradeLineDto> Grades, string Reason, string? ReferenceNo);
