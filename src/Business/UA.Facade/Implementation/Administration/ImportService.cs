using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class ImportService(
    IRepository<ImportBatch> imports, IRepository<ImportError> errors, IRepository<UserAccount> accounts, IEnumerable<IImportHandler> handlers,
    MigrationReconciliation reconciliation, IDocumentService documents, IImportFileReader reader, IExportFileWriter writer, IAccessService access,
    IClock clock, AuditContext auditContext, IUnitOfWork unitOfWork) : IImportService
{
    /// <summary>One row more than allowed, with the lines above it, is enough to see that a file is too long.</summary>
    internal const int MaxFileRows = ImportTable.HeadingRows + IImportService.MaxRows + 1;

    /// <summary>The report stays readable; the first errors often explain the others.</summary>
    internal const int MaxErrors = 500;

    private readonly List<IImportHandler> _handlers = [.. handlers.OrderBy(h => h.Type)];

    public async Task<IReadOnlyList<ImportKindDto>> GetKindsAsync(CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        return
        [
            .. _handlers.Select(h => new ImportKindDto(h.Type.ToString(), h.Name, h.Description,
                [.. h.Columns.Select(c => new ImportColumnDto(c.Heading, c.IsRequired, c.Help, c.Example))]))
        ];
    }

    public async Task<FileDownload> GetTemplateAsync(string type, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var handler = Find(type);
        if (!writer.Supports(format))
            throw new BusinessRuleException(ImportTable.RuleId, "The template is an Excel or a CSV file. Choose one of the two.");

        // No list of the system leaves here, so this is no export of FR-SEC-12.
        return writer.Write(new ExportTable(handler.Name, $"import-{type.ToLowerInvariant()}", [handler.Description, "Enter the rows under the headings, without an empty heading or a new column."],
            [.. handler.Columns.Select(c => new ExportColumn(c.Heading))], []), format);
    }

    public async Task<PagedResult<ImportListItemDto>> SearchAsync(ImportSearchRequest request, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var query = Own(imports.Query().AsNoTracking());
        if (Enum.TryParse<ImportType>(request.Type, out var type))
            query = query.Where(i => i.ImportType == type);
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(i => new { i.Id, i.ImportType, i.SourceDocument.FileName, i.Status, i.TotalRows, i.CreatedAt, i.CreatedBy }).ToListAsync(cancellationToken);
        var names = await FindNamesAsync(rows.Select(r => r.CreatedBy), cancellationToken);
        return new PagedResult<ImportListItemDto>(
            [.. rows.Select(r => new ImportListItemDto(r.Id, NameOf(r.ImportType), r.FileName, r.Status.ToString(), r.TotalRows, r.CreatedAt, NameOf(r.CreatedBy, names)))],
            page, ListPaging.PageSize, total);
    }

    public async Task<ImportDetailsDto> GetAsync(int id, int errorPage = 1, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var import = await Own(imports.Query().AsNoTracking()).Include(i => i.SourceDocument).SingleOrDefaultAsync(i => i.Id == id, cancellationToken) ?? throw NotFound();
        var report = errors.Query().AsNoTracking().Where(e => e.ImportBatchId == id);
        var total = await report.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(errorPage, total);
        var rows = await report.OrderBy(e => e.RowNo).ThenBy(e => e.Id).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(e => new ImportErrorDto(e.RowNo, e.ColumnName, e.RejectedValue, e.Message)).ToListAsync(cancellationToken);
        var names = await FindNamesAsync([import.CreatedBy], cancellationToken);
        IReadOnlyList<ImportedGroupDto> groups = import.Status == ImportStatus.Imported
            ? await Find(import.ImportType.ToString()).FindImportedAsync(id, cancellationToken)
            : [];
        return new ImportDetailsDto(import.Id, import.ImportType.ToString(), NameOf(import.ImportType), import.SourceDocument.FileName, import.Status.ToString(),
            import.TotalRows, import.CreatedAt, NameOf(import.CreatedBy, names), import.ImportedAt,
            new PagedResult<ImportErrorDto>(rows, page, ListPaging.PageSize, total), groups, import.Status == ImportStatus.Validated,
            Convert.ToBase64String(import.RowVersion));
    }

    public async Task<int> UploadAsync(ImportFileRequest request, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var handler = Find(request.Type);
        var import = new ImportBatch { ImportType = handler.Type };
        await documents.SaveWithAsync(request.File, DocumentCategoryCodes.ImportFile, async document =>
        {
            var rows = ImportTable.Read(reader.Read(request.File.Content, document.ContentType, MaxFileRows), handler.Columns, IImportService.MaxRows);
            await handler.CheckAsync(rows, cancellationToken);
            import.SourceDocument = document;
            import.TotalRows = rows.Count;
            import.Status = Report(import, rows) ? ImportStatus.Validated : ImportStatus.Rejected;
            await imports.AddAsync(import, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return import.Id;
    }

    public async Task<bool> RunAsync(int id, string rowVersion, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var header = await Own(imports.Query().AsNoTracking()).Include(i => i.SourceDocument).SingleOrDefaultAsync(i => i.Id == id, cancellationToken) ?? throw NotFound();
        if (header.Status != ImportStatus.Validated)
            throw new BusinessRuleException(MigrationRule.RuleId, header.Status == ImportStatus.Imported
                ? "This file is imported already. Nothing needs to be done."
                : "This file has errors, so nothing of it is imported. Correct them in the file and upload it again.");
        if (Convert.ToBase64String(header.RowVersion) != rowVersion)
            throw new ConcurrencyException();

        var handler = Find(header.ImportType.ToString());
        var file = await documents.OpenAsync(header.SourceDocumentId, $"Import file {header.SourceDocument.FileName}", cancellationToken);
        var import = await imports.Query().SingleAsync(i => i.Id == id, cancellationToken);
        if (Convert.ToBase64String(import.RowVersion) != rowVersion)
            throw new ConcurrencyException(); // another request imported the file while this one opened it
        var rows = ImportTable.Read(reader.Read(file.Content, file.ContentType, MaxFileRows), handler.Columns, IImportService.MaxRows);
        var add = await handler.CheckAsync(rows, cancellationToken); // others may have changed the data since the upload
        var isRight = Report(import, rows);
        if (isRight)
        {
            await add(import);
            import.ImportedAt = clock.Now;
        }
        import.Status = isRight ? ImportStatus.Imported : ImportStatus.Rejected;
        auditContext.SkipsNewRows = true; // the entry of the import stands for its rows (ACA1, "Audit log")
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            auditContext.SkipsNewRows = false;
        }
        return isRight;
    }

    public async Task<FileDownload> OpenFileAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var import = await Own(imports.Query().AsNoTracking()).Include(i => i.SourceDocument).SingleOrDefaultAsync(i => i.Id == id, cancellationToken) ?? throw NotFound();
        return await documents.OpenAsync(import.SourceDocumentId, $"Import file {import.SourceDocument.FileName}", cancellationToken);
    }

    public async Task<ReconciliationDto> ReconcileAsync(CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        return await reconciliation.FindAsync(cancellationToken);
    }

    private Task RequireAsync(CancellationToken cancellationToken) => access.RequireForAsync(Permissions.ImportRun, departmentId: null, cancellationToken);

    /// <summary>Puts the problems of the rows into the error report. Returns whether there is none.</summary>
    private static bool Report(ImportBatch import, IReadOnlyList<ImportRow> rows)
    {
        var problems = rows.SelectMany(r => r.Problems).OrderBy(p => p.RowNo).ToList();
        foreach (var problem in problems.Take(MaxErrors))
            import.Errors.Add(new ImportError
            {
                ImportBatch = import, RowNo = problem.RowNo, ColumnName = problem.Column, RejectedValue = Shorten(problem.Value), Message = Shorten(problem.Message)!
            });
        if (problems.Count > MaxErrors)
            import.Errors.Add(new ImportError
            {
                ImportBatch = import, RowNo = problems[MaxErrors].RowNo,
                Message = $"From this row on there are {problems.Count - MaxErrors} more errors. Correct those above first, then upload the file again."
            });
        return problems.Count == 0;
    }

    /// <summary>The settlements of a payment gateway belong to the Accountant (FR-FIN-13) and have no handler here.</summary>
    private IQueryable<ImportBatch> Own(IQueryable<ImportBatch> query)
    {
        var types = _handlers.Select(h => h.Type).ToList();
        return query.Where(i => types.Contains(i.ImportType));
    }

    private IImportHandler Find(string type) =>
        _handlers.SingleOrDefault(h => h.Type.ToString() == type) ?? throw new NotFoundException("This kind of import does not exist. Choose one from the list.");

    private string NameOf(ImportType type) => _handlers.SingleOrDefault(h => h.Type == type)?.Name ?? type.ToString();

    private async Task<Dictionary<int, string>> FindNamesAsync(IEnumerable<int?> people, CancellationToken cancellationToken)
    {
        var ids = people.OfType<int>().Distinct().ToList();
        return await accounts.Query().AsNoTracking().Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
    }

    private static string NameOf(int? id, Dictionary<int, string> names) => id is { } one ? names.GetValueOrDefault(one, "Unknown") : "System";

    /// <summary>To the length that the log of an import keeps.</summary>
    internal static string? Shorten(string? text) => text is { Length: > 500 } ? text[..499] + "…" : text;

    private static NotFoundException NotFound() => new("This import does not exist. Choose one from the list.");
}
