using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Framework.Common;

namespace UA.Facade.Interface.Faculty;

/// <summary>
/// The profiles of faculty and staff members (FR-FAC-01 to FR-FAC-04). One person has one profile with one employee reference,
/// also with a post as a teacher and one in an office. A department role reaches only the people of its own department (SR-04).
/// Nobody changes the own designation, faculty type, post or status (BR-43). A profile is never deleted (BR-42).
/// </summary>
/// <remarks>
/// Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's scope. Every change throws
/// <see cref="Framework.Exceptions.ConcurrencyException"/> when someone changed the profile in the meantime.
/// </remarks>
public interface IEmployeeService
{
    Task<PagedResult<EmployeeListItemDto>> SearchAsync(EmployeeSearchRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such profile.</exception>
    Task<EmployeeDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The profile of the signed-in person, who needs no permission for it. Null without a profile.</summary>
    Task<EmployeeDto?> GetOwnAsync(CancellationToken cancellationToken = default);

    Task<EmployeeChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default);

    /// <summary>The first accounts without a profile whose name or user name holds the text. Empty without a text.</summary>
    Task<IReadOnlyList<AccountChoiceDto>> FindAccountsAsync(string? text, CancellationToken cancellationToken = default);

    /// <summary>One account that may get a profile.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The account cannot get a profile.</exception>
    Task<AccountChoiceDto> GetAccountAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>Adds a profile with its first post and the status Active from today. Returns its ID.</summary>
    Task<int> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the reference and the names. The English name is also the display name of the account.</summary>
    Task UpdateAsync(UpdateEmployeeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes the post as a teacher.</summary>
    Task SaveTeacherPostAsync(int id, string rowVersion, TeacherPostRequest post, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes the post in an office or department.</summary>
    Task SaveStaffPostAsync(int id, string rowVersion, StaffPostRequest post, CancellationToken cancellationToken = default);

    Task SaveQualificationAsync(SaveQualificationRequest request, CancellationToken cancellationToken = default);

    Task ChangeStatusAsync(ChangeStatusRequest request, CancellationToken cancellationToken = default);

    /// <summary>Puts an entry with the right date in the place of one with a wrong date.</summary>
    Task CorrectStatusDateAsync(CorrectStatusDateRequest request, CancellationToken cancellationToken = default);

    Task SavePhotoAsync(int id, string rowVersion, FileUpload photo, CancellationToken cancellationToken = default);

    /// <summary>The photo, for the person and for those who may see the profile. Opening it is logged.</summary>
    Task<FileDownload> OpenPhotoAsync(int id, CancellationToken cancellationToken = default);
}
