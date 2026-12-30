using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>The offerings of a teacher and the class lists (FR-FAC-07, FR-ACA-17).</summary>
/// <remarks>A teacher reaches only the offerings with a current assignment, everybody else those of the own departments (FR-FAC-08, SR-04).</remarks>
public interface IClassListService
{
    /// <summary>The offerings of the signed-in teacher, of every type of course.</summary>
    Task<MyOfferingsDto> GetMineAsync(int? termId, CancellationToken cancellationToken = default);

    Task<ClassListDto> GetAsync(int offeringId, int pageNumber, CancellationToken cancellationToken = default);

    /// <exception cref="UA.Framework.Exceptions.AccessDeniedException">A part-time or guest teacher does not export (FR-FAC-02).</exception>
    Task<FileDownload> ExportAsync(int offeringId, ExportFormat format, CancellationToken cancellationToken = default);

    /// <summary>The photo of a student on the list (FR-FAC-02).</summary>
    Task<FileDownload> OpenPhotoAsync(int offeringId, string studentId, CancellationToken cancellationToken = default);
}
