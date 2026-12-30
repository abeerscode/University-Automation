using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Framework.Common;

namespace UA.Facade.Interface.Faculty;

/// <summary>
/// The teachers of the offerings (FR-FAC-05, FR-FAC-09, UR-19). The department of the batch assigns them, also from other
/// departments. Nothing is overwritten: an assignment is ended and another one starts, so the history stays.
/// </summary>
/// <remarks>Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's departments.</remarks>
public interface IOfferingTeacherService
{
    Task<OfferingTeacherListDto> SearchAsync(OfferingTeacherSearchRequest request, CancellationToken cancellationToken = default);

    /// <summary>UI-30: the semesters that have not ended and still have offerings without a teacher; null when the user assigns none.</summary>
    Task<IReadOnlyList<OpenOfferingsDto>?> FindWithoutTeacherAsync(CancellationToken cancellationToken = default);

    Task<OfferingTeachersDto> GetAsync(int offeringId, CancellationToken cancellationToken = default);

    /// <summary>The teachers of all departments who can get an assignment now, without those of this offering.</summary>
    Task<IReadOnlyList<TeacherChoiceDto>> GetChoicesAsync(int offeringId, CancellationToken cancellationToken = default);

    Task AssignAsync(AssignTeacherRequest request, CancellationToken cancellationToken = default);

    /// <summary>Divides a shared offering anew.</summary>
    Task DivideAsync(int offeringId, string rowVersion, IReadOnlyDictionary<string, int> division, CancellationToken cancellationToken = default);

    /// <summary>Another teacher takes over with the same parts. Returns the ID of the offering.</summary>
    Task<int> ReplaceAsync(ReplaceTeacherRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes a teacher off the offering. Returns the ID of the offering.</summary>
    Task<int> EndAsync(EndTeacherRequest request, CancellationToken cancellationToken = default);
}

/// <summary>The mentor of each section (FR-FAC-10).</summary>
public interface IMentorService
{
    /// <summary>The sections of the user's departments whose batch is not archived.</summary>
    Task<PagedResult<SectionMentorDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default);

    Task<MentorDto> GetAsync(int sectionId, CancellationToken cancellationToken = default);

    /// <summary>Gives the section a mentor; the one before is ended with the reason.</summary>
    Task AssignAsync(int sectionId, string rowVersion, int facultyId, string? reason, CancellationToken cancellationToken = default);

    Task EndAsync(int sectionId, string rowVersion, string reason, CancellationToken cancellationToken = default);
}
