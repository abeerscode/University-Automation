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

    Task<FileDownload> ExportAsync(int offeringId, ExportFormat format, CancellationToken cancellationToken = default);
}
