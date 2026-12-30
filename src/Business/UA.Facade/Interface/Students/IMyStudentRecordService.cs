using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;

namespace UA.Facade.Interface.Students;

/// <summary>
/// The own record of the signed-in student (FR-STU-16). A student changes only the phone, the addresses and the photo, without an
/// approval. It needs no permission: the record is found by the signed-in person, never by an ID from the request (SR-04).
/// </summary>
public interface IMyStudentRecordService
{
    /// <returns>Null when the signed-in person is no student.</returns>
    Task<MyStudentRecordDto?> GetAsync(CancellationToken cancellationToken = default);

    Task SaveAddressesAsync(MyAddressesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Asks for the present password and sends a notice to the email address (STU1, open point 9).</summary>
    Task ChangeMobileNumberAsync(MyMobileNumberRequest request, CancellationToken cancellationToken = default);

    Task SavePhotoAsync(string rowVersion, FileUpload file, CancellationToken cancellationToken = default);

    Task<FileDownload> OpenPhotoAsync(CancellationToken cancellationToken = default);
}
