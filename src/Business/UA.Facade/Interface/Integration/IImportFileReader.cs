using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Integration;

/// <summary>Reads the cells of an Excel or CSV file (SR-18). Implemented in UA.Integration (ADR-0013).</summary>
public interface IImportFileReader
{
    /// <summary>The rows that have a value, as text: numbers with a point, dates as yyyy-MM-dd.</summary>
    /// <param name="content">The file.</param>
    /// <param name="contentType">The type that the content showed (SR-20).</param>
    /// <param name="maxRows">Reading ends after this many rows that are not empty.</param>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The file cannot be read as one table.</exception>
    IReadOnlyList<ImportFileRow> Read(byte[] content, string contentType, int maxRows);
}
