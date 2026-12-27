using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.DTO.Administration;

/// <summary>A kind of import that is built, with the table its file must hold (FR-SEC-14).</summary>
/// <param name="Type">The code of the import, for example Curriculum.</param>
/// <param name="Name">For example "Curricula".</param>
/// <param name="Description">What one row is, and what must be there before.</param>
public sealed record ImportKindDto(string Type, string Name, string Description, IReadOnlyList<ImportColumnDto> Columns);

public sealed record ImportColumnDto(string Heading, bool IsRequired, string Help, string Example);

public sealed record ImportSearchRequest(string? Type, int PageNumber = 1);

public sealed record ImportListItemDto(
    int Id, string Name, string FileName, string Status, int? TotalRows, DateTimeOffset UploadedAt, string UploadedBy);

/// <param name="Errors">One page of the error report.</param>
/// <param name="Groups">What an Imported file brought, as it is in the system now.</param>
/// <param name="MayImport">The file is checked and waits.</param>
public sealed record ImportDetailsDto(
    int Id, string Type, string Name, string FileName, string Status, int? TotalRows, DateTimeOffset UploadedAt, string UploadedBy,
    DateTimeOffset? ImportedAt, PagedResult<ImportErrorDto> Errors, IReadOnlyList<ImportedGroupDto> Groups, bool MayImport, string RowVersion);

public sealed record ImportErrorDto(int RowNo, string? ColumnName, string? RejectedValue, string Message);

/// <summary>Imported rows that belong together, for the comparison with the official lists.</summary>
/// <param name="Name">For example "BSC-CSE, curriculum from 2022".</param>
/// <param name="Rows">How many rows of the file it holds now.</param>
/// <param name="Details">For example "148 credits".</param>
public sealed record ImportedGroupDto(string Name, int Rows, string Details);

public sealed record ImportFileRequest(string Type, FileUpload File);

/// <summary>The running batches as the system has them (FR-SEC-14, A-07).</summary>
/// <param name="Waiting">Imported curricula that wait for the Registrar's approval.</param>
public sealed record ReconciliationDto(
    IReadOnlyList<ReconciledBatchDto> Batches, IReadOnlyList<WaitingCurriculumDto> Waiting, int BatchCount, int SectionCount, int SeatCount);

/// <param name="Status">Complete, To check or No batch.</param>
/// <param name="CurriculumId">Null, with everything after it, when there is no batch of this year.</param>
public sealed record ReconciledBatchDto(
    string ProgramCode, int AdmissionYear, string Status, IReadOnlyList<string> Problems, int? CurriculumId = null, int? CurriculumVersionNo = null,
    int? CurriculumFromYear = null, int CourseCount = 0, decimal Credits = 0, int SectionCount = 0, int Seats = 0, bool IsImported = false);

public sealed record WaitingCurriculumDto(int Id, string ProgramCode, int VersionNo, int EffectiveFromYear, int CourseCount, decimal Credits);
