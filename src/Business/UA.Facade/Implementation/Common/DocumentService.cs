using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;

namespace UA.Facade.Implementation.Common;

internal sealed class DocumentService(
    IRepository<DocumentCategory> categories, IRepository<UploadedDocument> documents, IUnitOfWork unitOfWork,
    IFileStore fileStore, IAuditLogWriter auditLog) : IDocumentService
{
    private const string RuleId = "SR-20";
    private const int MaxFileNameLength = 260; // sec.UploadedDocument.FileName

    public async Task SaveWithAsync(
        FileUpload upload, string categoryCode, Func<UploadedDocument, Task> save, CancellationToken cancellationToken = default)
    {
        var category = await categories.Query().AsNoTracking().Include(c => c.FileTypes)
            .SingleAsync(c => c.Code == categoryCode, cancellationToken);
        if (upload.Content.Length == 0)
            throw new BusinessRuleException(RuleId, "The file is empty. Choose another file.");
        if (upload.Content.Length > category.MaxSizeKb * 1024L)
            throw new BusinessRuleException(RuleId, $"The file is larger than {category.MaxSizeKb} KB. Make it smaller, for example by scanning in black and white.");

        var allowed = category.FileTypes.Where(type => type.IsAllowed).Select(type => type.ContentType).ToList();
        var contentType = FileContent.DetectType(upload.Content);
        if (contentType is null || !allowed.Contains(contentType))
            throw new BusinessRuleException(RuleId,
                $"This type of file is not accepted here. Choose one of these: {string.Join(", ", allowed.Select(ShortName).Order())}.");

        var name = Path.GetFileName(upload.FileName.Replace('\\', '/'));
        var document = new UploadedDocument
        {
            DocumentCategoryId = category.Id,
            ContentType = contentType,
            FileName = name.Length > MaxFileNameLength ? name[^MaxFileNameLength..] : name,
            StorageKey = await fileStore.SaveAsync(upload.Content, cancellationToken),
            SizeBytes = upload.Content.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(upload.Content))
        };
        try
        {
            await save(document);
        }
        catch (Exception exception) when (exception is BusinessRuleException or ConcurrencyException)
        {
            // Nothing was saved. After any other failure this is not certain, and a file too many is better than a lost one.
            await fileStore.DeleteAsync(document.StorageKey, CancellationToken.None);
            throw;
        }
    }

    public async Task<FileDownload> OpenAsync(int documentId, string subject, CancellationToken cancellationToken = default)
    {
        var document = await documents.Query().AsNoTracking().Include(d => d.FileType).ThenInclude(t => t.DocumentCategory)
            .SingleOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document is null || document.PurgedAt is not null)
            throw new NotFoundException("This file does not exist any more.");

        var content = await fileStore.ReadAsync(document.StorageKey, cancellationToken);
        if (Convert.ToHexString(SHA256.HashData(content)) != document.Sha256)
            throw new InvalidOperationException($"The stored file of document {documentId} is not the one that was uploaded.");

        if (document.FileType.DocumentCategory.IsPersonalData)
        {
            await auditLog.AddAsync(AuditAction.Viewed, ModuleCodes.Administration, "sec.UploadedDocument",
                documentId.ToString(CultureInfo.InvariantCulture), subject, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new FileDownload(document.FileName, document.ContentType, content);
    }

    private static string ShortName(string contentType) =>
        contentType == FileContent.Excel ? "XLSX" : contentType[(contentType.LastIndexOf('/') + 1)..].ToUpperInvariant();
}
