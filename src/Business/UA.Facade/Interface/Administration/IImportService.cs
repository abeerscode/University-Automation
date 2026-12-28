using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// The import of the data of the running batches (FR-SEC-14, SR-18). A file is checked when it is uploaded. Nothing of it is
/// saved while one row is wrong, and nothing before the System Administrator starts the import of a checked file.
/// </summary>
public interface IImportService
{
    /// <summary>
    /// The most rows of one file, so that an import stays below the 10 seconds of SR-15. The curricula and batches of a
    /// university are far fewer, and its students come in one file for each department.
    /// TODO FR-SEC-14 (IMPORT-3): the results are more rows and need a background job.
    /// </summary>
    const int MaxRows = 1_500;

    /// <summary>The kinds of import, in the order in which they are done.</summary>
    Task<IReadOnlyList<ImportKindDto>> GetKindsAsync(CancellationToken cancellationToken = default);

    /// <summary>An empty file with the headings.</summary>
    Task<FileDownload> GetTemplateAsync(string type, ExportFormat format, CancellationToken cancellationToken = default);

    Task<PagedResult<ImportListItemDto>> SearchAsync(ImportSearchRequest request, CancellationToken cancellationToken = default);

    Task<ImportDetailsDto> GetAsync(int id, int errorPage = 1, CancellationToken cancellationToken = default);

    /// <summary>Stores the file with the result of its check: Validated, or Rejected with the error report.</summary>
    /// <returns>The ID of the import.</returns>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The file is not such a table; nothing is stored.</exception>
    Task<int> UploadAsync(ImportFileRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks the rows again and saves all of them, or none.</summary>
    /// <returns>False when the data changed since the check and the file is now Rejected.</returns>
    Task<bool> RunAsync(int id, string rowVersion, CancellationToken cancellationToken = default);

    /// <summary>The uploaded file. Opening it is logged.</summary>
    Task<FileDownload> OpenFileAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Every year that may still have a running batch, for the comparison with the official lists.</summary>
    Task<ReconciliationDto> ReconcileAsync(CancellationToken cancellationToken = default);
}
