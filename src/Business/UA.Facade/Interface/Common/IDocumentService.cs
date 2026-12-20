using UA.Entities.Administration;
using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Common;

/// <summary>
/// Uploaded files for the other services of the Facade (SR-20). The service that owns the record decides who may add or
/// open its document, before it calls this one.
/// </summary>
internal interface IDocumentService
{
    /// <summary>
    /// Checks type and size, stores the file and lets the owner save its row together with the record. The file is removed
    /// again when a rule or another user's change stops the save.
    /// </summary>
    /// <param name="upload">The file from the form.</param>
    /// <param name="categoryCode">A constant of <see cref="Framework.Constants.DocumentCategoryCodes"/>.</param>
    /// <param name="save">Links the new row to the record and saves both.</param>
    /// <param name="cancellationToken">Ends the upload.</param>
    Task SaveWithAsync(FileUpload upload, string categoryCode, Func<UploadedDocument, Task> save, CancellationToken cancellationToken = default);

    /// <summary>Reads the file. Opening personal data is logged first (NFR-PRV-01).</summary>
    /// <param name="documentId">The ID of the document.</param>
    /// <param name="subject">What the document belongs to, for the audit log.</param>
    /// <param name="cancellationToken">Ends the download.</param>
    Task<FileDownload> OpenAsync(int documentId, string subject, CancellationToken cancellationToken = default);
}
