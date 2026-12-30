using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>
/// The mark schemes of the departments (FR-EXM-11, BR-13 to BR-15). The Chairman keeps those of the own department. A saved
/// version never changes: a change is a new version, which applies from the next semester (SR-03).
/// </summary>
public interface IMarkSchemeService
{
    Task<IReadOnlyList<MarkSchemeListItemDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<MarkSchemeDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The departments for which the user may add a scheme.</summary>
    Task<IReadOnlyList<MarkSchemeDepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>The course types, each with the parts that it can have.</summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>> GetCourseTypes();

    /// <summary>Another scheme for a course type.</summary>
    /// <returns>The ID of the scheme.</returns>
    Task<int> AddAsync(AddMarkSchemeRequest request, CancellationToken cancellationToken = default);

    /// <summary>A new version; the offerings of semesters that have not started get it at once.</summary>
    /// <returns>The first day of the new version.</returns>
    Task<DateOnly> ChangeAsync(ChangeMarkSchemeRequest request, CancellationToken cancellationToken = default);

    Task SaveAsync(SaveMarkSchemeRequest request, CancellationToken cancellationToken = default);
}
