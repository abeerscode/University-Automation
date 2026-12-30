using System.Globalization;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

/// <summary>
/// The one way out for an Excel, CSV or PDF export (FR-SEC-12): the export permission is checked, and an export of
/// personal data is written to the audit log and saved before the file reaches the user.
/// </summary>
internal sealed class Exporter(
    IAccessService access, IExportFileWriter writer, IAuditLogWriter auditLog, IUnitOfWork unitOfWork, IClock clock)
{
    /// <summary>The rows below the heading that fit on one Excel sheet (1,048,576 rows in all).</summary>
    public const int MaxRows = 1_048_575;

    /// <summary>Checks before the rows are loaded: the export permission, the format and the number of rows.</summary>
    /// <param name="exportPermission">The export permission of the list, for example SEC.Audit.Export.</param>
    /// <param name="departmentId">The department of the list, or null for the whole university.</param>
    /// <param name="format">The file type the user chose.</param>
    /// <param name="rowCount">How many rows the filters select.</param>
    /// <param name="cancellationToken">Ends the check.</param>
    public async Task CheckAsync(string exportPermission, int? departmentId, ExportFormat format, int rowCount,
        CancellationToken cancellationToken)
    {
        await access.RequireForAsync(exportPermission, departmentId, cancellationToken);
        CheckFile(format, rowCount);
    }

    /// <summary>The format and the number of rows alone, for a list whose right to export follows from an assignment.</summary>
    public void CheckFile(ExportFormat format, int rowCount)
    {
        if (!writer.Supports(format))
        {
            throw new BusinessRuleException("FR-SEC-12",
                $"{Name(format)} export is not available. Choose another file type.");
        }

        if (rowCount > MaxRows)
        {
            throw new BusinessRuleException("FR-SEC-12",
                $"The filters select {rowCount.ToString("#,##0", CultureInfo.InvariantCulture)} rows, more than one file can hold " +
                $"({MaxRows.ToString("#,##0", CultureInfo.InvariantCulture)}). Choose a shorter period or more filters, and export in parts.");
        }
    }

    /// <summary>The line "Exported on …" for the notes of the table.</summary>
    public string ExportedOn() => "Exported on " + clock.Now.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);

    /// <summary>Writes the file and, for personal data, the audit entry, which is saved first.</summary>
    /// <param name="table">The rows, already limited to what the user may see.</param>
    /// <param name="format">The file type, checked by <see cref="CheckAsync"/>.</param>
    /// <param name="moduleCode">The module of the list.</param>
    /// <param name="reportCode">A constant of <see cref="Framework.Constants.ReportCodes"/>.</param>
    /// <param name="filters">The filters in words, for the audit log.</param>
    /// <param name="hasPersonalData">True when the rows name or describe people.</param>
    /// <param name="cancellationToken">Ends the export.</param>
    public async Task<FileDownload> WriteAsync(ExportTable table, ExportFormat format, string moduleCode, string reportCode,
        string filters, bool hasPersonalData, CancellationToken cancellationToken)
    {
        var file = writer.Write(table, format);
        if (hasPersonalData)
        {
            var rows = table.Rows.Count == 1 ? "1 row" : table.Rows.Count.ToString("#,##0", CultureInfo.InvariantCulture) + " rows";
            await auditLog.AddAsync(AuditAction.Exported, moduleCode, reportCode, null,
                $"{Name(format)}, {rows}. {filters}", cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return file;
    }

    private static string Name(ExportFormat format) => format switch
    {
        ExportFormat.Csv => "CSV",
        ExportFormat.Pdf => "PDF",
        _ => "Excel"
    };
}
