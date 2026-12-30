using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Examinations;
using UA.Facade.DTO.Finance;

namespace UA.Facade.DTO.Common;

/// <summary>
/// One dashboard for everybody (UI-22, UI-23): the part of each role the user holds, then the latest notices (UI-26). A part is
/// null when the user does not hold its role. The other boxes of UI-27 to UI-35 come with their modules (FR-SEC-11).
/// </summary>
/// <param name="University">UI-31, FR-SEC-11: for the Registrar, the students of each department by status.</param>
/// <param name="Department">UI-30, FR-SEC-11: for a Chairman or Coordinator, the students of each batch by status.</param>
/// <param name="Student">UI-27: for a student.</param>
/// <param name="Finance">UI-33: for the Accountant.</param>
/// <param name="Classes">UI-27, UI-29: the classes of today of a student or teacher.</param>
/// <param name="ToRecord">UI-29: the classes of a teacher whose attendance is not recorded.</param>
/// <param name="LowAttendance">UI-29: for a mentor, the students of the section below the collegiate percentage.</param>
/// <param name="Standings">UI-30: for a Chairman or Coordinator, the attendance of the department.</param>
/// <param name="Registrations">UI-31: for the Registrar.</param>
/// <param name="Examinations">UI-32: for the Controller and the examination office, the examinations that are not over.</param>
/// <param name="ExamDuties">UI-29, UI-32: what the user sets, examines or tabulates in the latest semester, and the committees of the user.</param>
/// <param name="ToDo">UI-26: what waits for the user; null for a user who has nothing of this kind to do.</param>
public sealed record DashboardDto(
    AdministratorDashboardDto? Administrator, StudentCountsDto? University, StudentCountsDto? Department, DashboardToDoDto? ToDo,
    IReadOnlyList<PublishedNoticeDto> LatestNotices, StudentBoxesDto? Student = null, FinanceSummaryDto? Finance = null, RegistrationCountsDto? Registrations = null, MyDayDto? Classes = null,
    IReadOnlyList<ClassToRecordDto>? ToRecord = null, int? LowAttendance = null, StandingCountsDto? Standings = null, IReadOnlyList<ExamEventListItemDto>? Examinations = null,
    IReadOnlyList<MyExamDutyDto>? ExamDuties = null);

/// <summary>UI-27. CGPA and the examinations come with FR-EXM-17 and FR-EXM-05.</summary>
/// <param name="ToPay">All open dues.</param>
/// <param name="PayBy">The earliest date of an open due.</param>
/// <param name="RegistrationState">As on the page of the registration.</param>
/// <param name="Attendance">The average of the present semester; null while no class counts.</param>
/// <param name="SubmitUntil">Set while the student has to submit the registration, and can.</param>
/// <param name="EnterUntil">The same for the exam entry form.</param>
public sealed record StudentBoxesDto(decimal ToPay, decimal Overdue, DateOnly? PayBy, string? RegistrationState, DateOnly? SubmitUntil, decimal? Attendance = null, string? Standing = null,
    DateOnly? EnterUntil = null);

/// <summary>UI-31: the registrations of the current semester, by state.</summary>
public sealed record RegistrationCountsDto(OfferingTermDto Term, IReadOnlyDictionary<string, int> Counts);

/// <param name="Statuses">The statuses that occur, always with Active; the columns of the table.</param>
/// <param name="Rows">One row per department or batch, each with a count for every status.</param>
public sealed record StudentCountsDto(IReadOnlyList<string> Statuses, IReadOnlyList<StudentCountRowDto> Rows)
{
    public int Total(string status) => Statuses.ToList().IndexOf(status) is >= 0 and var column ? Rows.Sum(r => r.Counts[column]) : 0;
}

/// <param name="Batch">The year of the batch; null for a whole department.</param>
public sealed record StudentCountRowDto(int DepartmentId, string DepartmentCode, int? Batch, IReadOnlyList<int> Counts);

/// <param name="Notices">Notices that the user can decide, the oldest first; null when the user approves none.</param>
/// <param name="RecordsWithGaps">Student records with missing data, for the office that fills them in; null for everybody else.</param>
/// <param name="WithoutTeacher">Semesters with offerings that nobody teaches, for the department that assigns teachers; null for everybody else.</param>
/// <param name="MakeUpsToDecide">Requests for a make-up test that wait for the Chairman; null for everybody else.</param>
/// <param name="MarksToEnter">Marks of held tests that are missing in the courses of the teacher; null for everybody else.</param>
/// <param name="WithoutCommittee">Semesters with batches that have no examination committee yet, for the Chairman who records it; null for everybody else.</param>
public sealed record DashboardToDoDto(
    IReadOnlyList<NoticeListItemDto>? Notices, int? RecordsWithGaps, IReadOnlyList<OpenOfferingsDto>? WithoutTeacher = null, int? ExcusesToDecide = null,
    IReadOnlyList<OpenOfferingsDto>? WithoutCommittee = null, int? MakeUpsToDecide = null, int? MarksToEnter = null);

/// <summary>UI-30: the offerings of one semester without a teacher who is active, or its batches without an examination committee.</summary>
public sealed record OpenOfferingsDto(int TermId, int CalendarYear, int SemesterNo, int Count);

/// <summary>
/// UI-34. Each value is null when no role of the user allows the page it comes from, and the box is then left out.
/// </summary>
/// <param name="ActiveUsers">Accounts that can be used today.</param>
/// <param name="LockedAccounts">Accounts locked now after failed sign-ins (FR-SEC-01).</param>
/// <param name="FailedMessages">Emails and SMS that could not be delivered in the last <see cref="DashboardDefaults.FailedMessageDays"/> days.</param>
/// <param name="Backup">The last full backup, or whether backups are set up at all (FR-SEC-13).</param>
/// <param name="LatestAudit">The latest changes in the administration of the system (FR-SEC-07).</param>
public sealed record AdministratorDashboardDto(
    int? ActiveUsers, int? LockedAccounts, int? FailedMessages, BackupSummaryDto? Backup, IReadOnlyList<AuditListItemDto>? LatestAudit);

public sealed record BackupSummaryDto(bool IsSetUp, DateTimeOffset? LastFull);

public static class DashboardDefaults
{
    /// <summary>The number of notices and audit entries a dashboard shows; the full lists have their own pages.</summary>
    public const int LatestCount = 5;

    public const int FailedMessageDays = 7;
}
