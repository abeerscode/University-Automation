using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>The class routines (FR-ACA-11, UR-19).</summary>
/// <remarks>Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's departments.</remarks>
public interface IRoutineService
{
    /// <summary>The sections that study in the semester, with the state of their routine. For who prepares routines.</summary>
    Task<RoutineListDto> ListAsync(int? termId, int? departmentId, int pageNumber, CancellationToken cancellationToken = default);

    Task<SectionRoutineDetailsDto> GetAsync(int termId, int sectionId, CancellationToken cancellationToken = default);

    /// <param name="slotId">Null for a new class of the offering.</param>
    Task<RoutineSlotFormDto> GetFormAsync(int termId, int sectionId, int? offeringId, int? slotId, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes a weekly class. After the publication the old one ends and a new one starts, and the people concerned are told.</summary>
    /// <returns>The clashes, in words: then nothing is saved, unless the request accepts them.</returns>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">A value cannot be used.</exception>
    Task<IReadOnlyList<string>> SaveSlotAsync(SaveRoutineSlotRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes a weekly class out.</summary>
    /// <param name="slotId">The class.</param>
    /// <param name="rowVersion">Of the routine.</param>
    /// <param name="from">The first day without it; null for as soon as possible.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    Task EndSlotAsync(int slotId, string rowVersion, DateOnly? from, CancellationToken cancellationToken = default);

    /// <summary>Shows the routine to the students and teachers, and tells them.</summary>
    /// <returns>The clashes, in words: then it is not published, unless they are accepted.</returns>
    Task<IReadOnlyList<string>> PublishAsync(int termId, int sectionId, string rowVersion, IReadOnlyCollection<string> acceptedClashes, CancellationToken cancellationToken = default);

    /// <summary>The report of Section 12.1: the week of a section, a teacher or a room. Drafts are left out.</summary>
    Task<WeekDto> GetWeekAsync(WeekRequest request, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportWeekAsync(WeekRequest request, ExportFormat format, CancellationToken cancellationToken = default);
}

/// <summary>The own published routine of the signed-in student or teacher.</summary>
public interface IMyRoutineService
{
    /// <summary>Null when the account belongs to no student and no teacher.</summary>
    Task<MyRoutineDto?> GetAsync(int? termId, CancellationToken cancellationToken = default);

    /// <summary>For the dashboard. Null when no routine with coming classes is published for the user. A holiday has no class.</summary>
    Task<MyDayDto?> FindDayAsync(CancellationToken cancellationToken = default);
}

/// <summary>The class periods of a department, in versions (FR-ACA-11, SR-03).</summary>
public interface IClassPeriodService
{
    Task<IReadOnlyList<ClassPeriodsDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>The new periods hold from the next semester.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">Periods overlap, or a routine of that semester uses the present ones.</exception>
    /// <returns>The first day.</returns>
    Task<DateOnly> SaveAsync(int departmentId, int versionNo, IReadOnlyCollection<TimeOnly> theory, IReadOnlyCollection<TimeOnly> sessional, string reason, CancellationToken cancellationToken = default);
}
