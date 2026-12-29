using UA.Facade.DTO.Students;

namespace UA.Facade.Interface.Students;

/// <summary>
/// Section changes inside a batch (FR-STU-05, FR-STU-06, BR-03): only by the Department Coordinator, with the approval of the
/// Department Chairman (type SECT). Another batch needs a readmission (BR-24).
/// </summary>
public interface IStudentSectionService
{
    Task<StudentSectionFormDto> GetFormAsync(string studentId, CancellationToken cancellationToken = default);

    Task ChangeAsync(ChangeSectionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Another first day for a section change. The wrong entry stays in the history (BR-42).</summary>
    Task CorrectDateAsync(CorrectSectionDateRequest request, CancellationToken cancellationToken = default);
}
