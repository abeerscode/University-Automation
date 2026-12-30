using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Integration;

/// <summary>Turns an official document into a PDF (SR-17, UI-63). Implemented in UA.Integration (ADR-0016).</summary>
public interface IDocumentWriter
{
    FileDownload Write(PrintedDocument document);
}
