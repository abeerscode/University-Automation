using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Integration;

/// <summary>Turns a list into an Excel, CSV or PDF file (FR-SEC-12, SR-17). Implemented in UA.Integration (ADR-0013, ADR-0016).</summary>
public interface IExportFileWriter
{
    /// <summary>Whether this format can be written.</summary>
    bool Supports(ExportFormat format);

    /// <exception cref="NotSupportedException">The format is not supported.</exception>
    FileDownload Write(ExportTable table, ExportFormat format);
}
