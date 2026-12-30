using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.DTO.Faculty;

/// <param name="Text">Part of a name or of the employee reference.</param>
/// <param name="Post">Teacher or Staff; null for both.</param>
/// <param name="DepartmentId">Of either post; null for all.</param>
/// <param name="FacultyType">FullTime, PartTime or Guest; null for all.</param>
/// <param name="Status">Active, OnLeave or Left; null for all.</param>
public sealed record EmployeeSearchRequest(
    string? Text, string? Post, int? DepartmentId, string? FacultyType, string? Status, int PageNumber, SortOrder? Sort = null);

/// <summary>The columns that sort the list of faculty and staff (UI-40); by name when nothing is chosen.</summary>
public static class EmployeeSort
{
    public const string Name = "name";
    public const string Reference = "reference";
    public const string Status = "status";
}

/// <param name="Teaching">The designation as a teacher; null for a person who does not teach.</param>
/// <param name="StaffPost">The designation in an office or department; null without such a post.</param>
/// <param name="Places">The codes of the departments and the office.</param>
/// <param name="MayEdit">The user may change the names and the reference.</param>
public sealed record EmployeeListItemDto(
    int Id, string EmployeeReference, string Name, string? Teaching, string? FacultyType, string? StaffPost, IReadOnlyList<string> Places,
    string Status, bool MayEdit);

/// <summary>The profile of a faculty or staff member (FR-FAC-01 to FR-FAC-04).</summary>
/// <param name="RowVersion">A change names it, so that two people do not overwrite each other (SR-12).</param>
/// <param name="Email">Kept on the account; only the System Administrator changes it.</param>
/// <param name="Teacher">Null for a person who never taught.</param>
/// <param name="Staff">Null for a person who never had an office post.</param>
/// <param name="History">Every entry of the status history, newest first.</param>
/// <param name="Rights">What the user may do with this profile, to show only the buttons that work.</param>
public sealed record EmployeeDto(
    int Id, string RowVersion, string EmployeeReference, string NameEnglish, string? NameBangla, string? Email, string? MobileNumber,
    bool HasPhoto, string Status, TeacherPostDto? Teacher, StaffPostDto? Staff, IReadOnlyList<StatusEntryDto> History, EmployeeRightsDto Rights);

/// <param name="IsActive">False when the person no longer teaches but keeps an office post.</param>
/// <param name="IsLimited">A part-time or guest teacher, who sees only the assigned offerings (FR-FAC-02).</param>
public sealed record TeacherPostDto(
    int DepartmentId, string DepartmentName, string Designation, string FacultyType, string? Specialisation, bool IsActive, bool IsLimited,
    IReadOnlyList<QualificationDto> Qualifications);

/// <param name="IsActive">False for a line entered by mistake, shown only to those who may change it.</param>
public sealed record QualificationDto(int Id, string Degree, string? Subject, string Institution, int? AwardedYear, bool IsActive);

public sealed record StaffPostDto(
    string Designation, int? DepartmentId, string? DepartmentName, int? OfficeId, string? OfficeName, bool IsActive);

/// <param name="OldStatus">Null for the entry made with the profile.</param>
/// <param name="Reason">Shown to the person and to those who may change the status; null for others.</param>
/// <param name="IsCorrected">Another entry took its place, because its date was wrong.</param>
public sealed record StatusEntryDto(
    int Id, string? OldStatus, string NewStatus, DateOnly EffectiveDate, string? Reason, string? OrderReferenceNo, string EnteredBy,
    DateTimeOffset EnteredAt, bool IsCorrected);

/// <param name="IsOwn">Nobody changes the own designation, type, post or status (BR-43).</param>
/// <param name="MayChangeProfile">Reference, names and photo.</param>
/// <param name="MayChangeTeaching">The post as a teacher and the qualifications.</param>
/// <param name="MayChangeStaffPost">The post in an office or department.</param>
/// <param name="MayChangeStatus">The status and its dates.</param>
public sealed record EmployeeRightsDto(
    bool IsOwn, bool MayChangeProfile, bool MayChangeTeaching, bool MayChangeStaffPost, bool MayChangeStatus);

/// <summary>What the forms of the user offer.</summary>
/// <param name="TeachingDepartments">Where the user may keep profiles of teachers.</param>
/// <param name="StaffDepartments">Where the user may keep profiles of department staff.</param>
/// <param name="Offices">The offices in use; empty for a user who may not keep profiles of office staff.</param>
/// <param name="ViewDepartments">The departments whose people the user sees, for the filter.</param>
public sealed record EmployeeChoicesDto(
    IReadOnlyList<DepartmentDto> TeachingDepartments, IReadOnlyList<DepartmentDto> StaffDepartments, IReadOnlyList<OfficeChoiceDto> Offices,
    IReadOnlyList<DepartmentDto> ViewDepartments)
{
    public bool MayAddTeacher => TeachingDepartments.Count > 0;

    public bool MayAddStaff => StaffDepartments.Count > 0 || Offices.Count > 0;
}

public sealed record OfficeChoiceDto(int Id, string Code, string Name);

/// <summary>An account without a profile: only what is needed to choose the right person.</summary>
public sealed record AccountChoiceDto(int Id, string UserName, string DisplayName);

/// <summary>A new profile with its first post: exactly one of the two.</summary>
public sealed record CreateEmployeeRequest(
    int AccountId, string EmployeeReference, string NameEnglish, string? NameBangla, TeacherPostRequest? Teacher, StaffPostRequest? Staff);

public sealed record TeacherPostRequest(int DepartmentId, string Designation, string FacultyType, string? Specialisation, bool IsActive = true);

/// <summary>Exactly one of department and office.</summary>
public sealed record StaffPostRequest(string Designation, int? DepartmentId, int? OfficeId, bool IsActive = true);

public sealed record UpdateEmployeeRequest(int Id, string RowVersion, string EmployeeReference, string NameEnglish, string? NameBangla);

/// <param name="QualificationId">Null to add a line.</param>
public sealed record SaveQualificationRequest(
    int EmployeeId, string RowVersion, int? QualificationId, string Degree, string? Subject, string Institution, int? AwardedYear, bool IsActive);

/// <param name="OrderReferenceNo">The paper order, where there is one (type ORD).</param>
public sealed record ChangeStatusRequest(
    int EmployeeId, string RowVersion, string Status, DateOnly EffectiveDate, string Reason, string? OrderReferenceNo);

public sealed record CorrectStatusDateRequest(int EmployeeId, string RowVersion, int EntryId, DateOnly EffectiveDate, string Reason);
