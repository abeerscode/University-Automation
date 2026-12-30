using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Framework.Common;

namespace UA.Facade.Interface.Students;

/// <summary>
/// The student records (FR-STU-01, FR-STU-02, FR-STU-17). A department role sees the students whose present batch is in its
/// department; only the Registrar's office changes a record. Nothing changes a student ID (BR-04).
/// </summary>
/// <remarks>
/// Every change needs a paper approval of the type RECO, except filling a gap of a migrated student and the first emergency contact
/// (FR-STU-16; STU1, open point 5).
/// </remarks>
public interface IStudentRecordService
{
    Task<PagedResult<StudentListItemDto>> SearchAsync(StudentSearchRequest request, CancellationToken cancellationToken = default);

    /// <summary>The students of the filters as a file (FR-SEC-12). The export is logged.</summary>
    Task<FileDownload> ExportAsync(StudentSearchRequest request, ExportFormat format, CancellationToken cancellationToken = default);

    Task<StudentFilterChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default);

    Task<StudentDto> GetAsync(string studentId, CancellationToken cancellationToken = default);

    /// <summary>The NID or birth registration number, for the Registrar's office only. Each view is logged first (NFR-PRV-01, NFR-PRV-02).</summary>
    Task<string> ShowIdentityNumberAsync(string studentId, CancellationToken cancellationToken = default);

    /// <summary>The name in English is also written to the account.</summary>
    Task UpdatePersonAsync(UpdatePersonRequest request, CancellationToken cancellationToken = default);

    /// <summary>The date of the admission and the number of readmissions before go-live, for a student from the old records only.</summary>
    Task CorrectAdmissionAsync(CorrectAdmissionRequest request, CancellationToken cancellationToken = default);

    Task UpdateAddressesAsync(UpdateAddressesRequest request, CancellationToken cancellationToken = default);

    Task UpdateContactsAsync(UpdateContactsRequest request, CancellationToken cancellationToken = default);

    Task SetIdentityNumberAsync(SetIdentityNumberRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes the SSC or the HSC result.</summary>
    Task SavePriorExamAsync(SavePriorExamRequest request, CancellationToken cancellationToken = default);

    Task SavePictureAsync(RecordChangeRequest change, StudentPicture picture, FileUpload file, CancellationToken cancellationToken = default);

    Task AddDocumentAsync(RecordChangeRequest change, string title, FileUpload file, CancellationToken cancellationToken = default);

    /// <summary>Takes a file added by mistake off the record. It is not deleted.</summary>
    Task HideDocumentAsync(RecordChangeRequest change, int documentId, CancellationToken cancellationToken = default);

    /// <summary>Opening a file of a student is logged (NFR-PRV-01).</summary>
    Task<FileDownload> OpenPictureAsync(string studentId, StudentPicture picture, CancellationToken cancellationToken = default);

    Task<FileDownload> OpenDocumentAsync(string studentId, int documentId, CancellationToken cancellationToken = default);
}
