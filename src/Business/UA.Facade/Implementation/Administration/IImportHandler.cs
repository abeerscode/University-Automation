using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Implementation.Administration;

/// <summary>
/// One kind of import (FR-SEC-14). <see cref="ImportService"/> reads the file, keeps the error report and saves; the handler of
/// the module knows the rows. Each part of the import adds its handler in the dependency injection.
/// </summary>
internal interface IImportHandler
{
    ImportType Type { get; }

    /// <summary>For example "Curricula".</summary>
    string Name { get; }

    string Description { get; }

    IReadOnlyList<ImportColumn> Columns { get; }

    /// <summary>Checks the rows against each other and the database, and reports what is wrong through the rows.</summary>
    /// <returns>Adds the records of the rows for the save. It is used only when no row has a problem.</returns>
    Task<Func<ImportBatch, Task>> CheckAsync(IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken);

    /// <summary>What the import brought, as it is in the system now.</summary>
    Task<IReadOnlyList<ImportedGroupDto>> FindImportedAsync(int importBatchId, CancellationToken cancellationToken);
}
