using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;

namespace UA.Facade.Interface.Faculty;

/// <summary>
/// The teaching load and the examination duties of each teacher in a semester (FR-FAC-11). A department sees its own teachers with all their
/// offerings, and of other teachers only what they teach in the department (FAC2).
/// </summary>
public interface ITeachingLoadService
{
    Task<TeachingLoadPageDto> SearchAsync(TeachingLoadRequest request, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportAsync(TeachingLoadRequest request, ExportFormat format, CancellationToken cancellationToken = default);
}
