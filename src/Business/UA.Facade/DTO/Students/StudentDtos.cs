using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.DTO.Students;

/// <summary>The filters of the student list (FR-STU-17). Null or false means all.</summary>
/// <param name="Text">A part of the ID or the name.</param>
/// <param name="Batch">The admission year of the present batch.</param>
/// <param name="Section">The name of the present section.</param>
/// <param name="YearSemester">For example "3-1"; finds active students only.</param>
/// <param name="OnlyWithGaps">Only the records that lack something Section 11.2 asks for.</param>
public sealed record StudentSearchRequest(
    string? Text = null, int? DepartmentId = null, int? Batch = null, string? Section = null, string? YearSemester = null, string? Status = null,
    bool OnlyWithGaps = false, int PageNumber = 1, SortOrder? Sort = null);

/// <summary>The columns that sort the list of students (UI-40); by student ID when nothing is chosen.</summary>
public static class StudentSort
{
    public const string Id = "id";
    public const string Name = "name";
    public const string Batch = "batch";
    public const string Status = "status";
}

/// <param name="YearSemester">For example "3-1"; null when the student is not enrolled or has finished the last semester.</param>
/// <param name="ExpectedReturn">For example "2027, semester 1", for a student who awaits readmission or is suspended (FR-STU-04).</param>
/// <param name="MayEdit">Whether the user may change the record.</param>
/// <param name="MayChangeStatus">Whether the user may enter a decision that changes the status (FR-STU-03).</param>
/// <param name="MayChangeSection">Whether the user may move the student to another section (FR-STU-06).</param>
public sealed record StudentListItemDto(
    string StudentId, string Name, string Program, int Batch, string Section, string? YearSemester, string Status, string? ExpectedReturn, bool MayEdit,
    bool MayChangeStatus, bool MayChangeSection);

/// <summary>What the user may filter by.</summary>
/// <param name="MayFindGaps">Whether the user may see the personal data, so also what is missing of it.</param>
public sealed record StudentFilterChoicesDto(
    IReadOnlyList<DepartmentDto> Departments, IReadOnlyList<int> Batches, IReadOnlyList<string> Sections, bool MayFindGaps, bool MayExport);

/// <summary>One student. The personal data is null for a user who may see only the header (NFR-PRV-01).</summary>
/// <param name="SuspendedUntil">The last day of the suspension of a suspended student.</param>
/// <param name="StudyLimit">The last day of the 7 years (BR-02), also printed on the ID card.</param>
public sealed record StudentDto(
    string StudentId, string RowVersion, string NameEnglish, string DepartmentName, string Program, int AdmissionBatch, int Batch, string Section,
    string Status, string? YearSemester, string? ExpectedReturn, DateOnly? SuspendedUntil, DateOnly StudyLimit, bool HasPhoto, bool IsMigrated,
    StudentPersonalDto? Personal, IReadOnlyList<StudentHistoryEntryDto> History, StudentRightsDto Rights);

/// <param name="IdentityNumberType">Which number is stored. The number itself comes only from <c>ShowIdentityNumberAsync</c>.</param>
/// <param name="Gaps">What Section 11.2 asks for and the record lacks, in words.</param>
public sealed record StudentPersonalDto(
    string? NameBangla, string FatherName, string MotherName, DateOnly DateOfBirth, string Gender, string Nationality, string? BloodGroup,
    string? IdentityNumberType, DateOnly AdmissionDate, int EarlierReadmissions, string? Email, string? MobileNumber, string? PresentAddress, string? PermanentAddress,
    ContactPersonDto Guardian, ContactPersonDto EmergencyContact, bool HasSignature, IReadOnlyList<PriorExamDto> PriorExams,
    IReadOnlyList<StudentDocumentDto> Documents, IReadOnlyList<RecordChangeDto> Changes, IReadOnlyList<string> Gaps);

public sealed record ContactPersonDto(string? Name, string? Relation, string? Mobile);

/// <param name="Level">SSC or HSC: what it counts as.</param>
/// <param name="Subjects">One subject per line, for example "Physics: A+".</param>
public sealed record PriorExamDto(
    string Level, string Name, string Board, string? RollNo, string? RegistrationNo, int PassingYear, string? GroupName, decimal Gpa, string Subjects);

public sealed record StudentDocumentDto(int Id, string Title, DateTimeOffset AddedAt);

/// <summary>A change of the record on a paper approval (FR-STU-16), with what it changed (UI-60).</summary>
public sealed record RecordChangeDto(DateTimeOffset EnteredAt, string EnteredBy, string ReferenceNo, string Reason, IReadOnlyList<ChangedValueDto> Values);

/// <param name="Of">The part of the record, for example "HSC, Physics"; null for the student.</param>
/// <param name="Field">The name of the field, for example "MotherName".</param>
public sealed record ChangedValueDto(string? Of, string Field, string? Old, string? New);

/// <summary>A change of the status or of the batch and section.</summary>
/// <param name="Old">Null for the first entry.</param>
/// <param name="IsCorrected">True when a later entry replaces it or takes it back.</param>
/// <param name="SuspendedUntil">The last day of a suspension.</param>
/// <param name="ExpectedReturn">For example "2027, semester 1".</param>
public sealed record StudentHistoryEntryDto(
    DateTimeOffset EnteredAt, string EnteredBy, DateOnly From, string? Old, string New, string? Reason, string? ReferenceNo, bool IsCorrected,
    DateOnly? SuspendedUntil = null, string? ExpectedReturn = null);

/// <param name="MayEdit">Whether the user may change the record, which needs the permission to see its personal data as well.</param>
/// <param name="MaySeeIdentityNumber">There is a number, and the user belongs to the Registrar's office (NFR-PRV-02).</param>
/// <param name="MayChangeIdentityNumber">Whether the user may enter or change the number.</param>
/// <param name="MayChangeStatus">Whether the user may enter a decision that changes the status (FR-STU-03).</param>
/// <param name="MayCorrectStatus">Whether an entry of the status history can be corrected by the user.</param>
/// <param name="MayTakeBackStatus">Whether the user may take back the last status (BR-42).</param>
/// <param name="MayChangeSection">Whether the user may move the student to another section (FR-STU-06).</param>
/// <param name="MayCorrectSection">Whether the user may correct the date of a section change.</param>
public sealed record StudentRightsDto(
    bool MayEdit, bool MaySeeIdentityNumber, bool MayChangeIdentityNumber, bool MayChangeStatus = false, bool MayCorrectStatus = false,
    bool MayTakeBackStatus = false, bool MayChangeSection = false, bool MayCorrectSection = false);

/// <summary>The student and the version that the user saw, with the paper approval of the change (FR-STU-16).</summary>
/// <param name="ApprovalReferenceNo">May be empty only when the change fills gaps (STU1, open point 5).</param>
public sealed record RecordChangeRequest(string StudentId, string RowVersion, string? ApprovalReferenceNo, string? Reason);

public sealed record UpdatePersonRequest(
    RecordChangeRequest Change, string NameEnglish, string? NameBangla, string FatherName, string MotherName, DateOnly DateOfBirth, string Gender,
    string Nationality, string? BloodGroup);

/// <param name="EarlierReadmissions">Readmissions before go-live (BR-24).</param>
public sealed record CorrectAdmissionRequest(RecordChangeRequest Change, DateOnly AdmissionDate, int EarlierReadmissions);

public sealed record UpdateAddressesRequest(RecordChangeRequest Change, string? PresentAddress, string? PermanentAddress);

public sealed record UpdateContactsRequest(RecordChangeRequest Change, ContactPersonDto Guardian, ContactPersonDto EmergencyContact);

/// <param name="Type">NationalId or BirthRegistration.</param>
public sealed record SetIdentityNumberRequest(RecordChangeRequest Change, string Type, string Number)
{
    /// <summary>The number must not reach a log (NFR-PRV-02).</summary>
    public override string ToString() => nameof(SetIdentityNumberRequest);
}

public sealed record SavePriorExamRequest(RecordChangeRequest Change, PriorExamDto Exam);

/// <summary>The two pictures of a student.</summary>
public enum StudentPicture
{
    Photo,
    Signature
}

/// <summary>What the student sees of the own record (FR-STU-16). The Registrar's Office changes the rest.</summary>
public sealed record MyStudentRecordDto(
    string StudentId, string RowVersion, string NameEnglish, string? NameBangla, string DepartmentName, string Program, int Batch, string Section,
    string FatherName, string MotherName, DateOnly DateOfBirth, string? BloodGroup, string? Email, string? MobileNumber, string? PresentAddress,
    string? PermanentAddress, ContactPersonDto Guardian, ContactPersonDto EmergencyContact, bool HasPhoto);

/// <param name="RowVersion">The version that the student saw, so that a change by the office is not overwritten (SR-12).</param>
public sealed record MyAddressesRequest(string RowVersion, string? PresentAddress, string? PermanentAddress);

/// <param name="Password">The present password: the number may later receive the link for a new one (STU1, open point 9).</param>
public sealed record MyMobileNumberRequest(string MobileNumber, string Password)
{
    /// <summary>The password must not reach a log.</summary>
    public override string ToString() => nameof(MyMobileNumberRequest);
}
