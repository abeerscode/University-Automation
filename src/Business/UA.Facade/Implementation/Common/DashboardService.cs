using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Interface.Faculty;
using UA.Facade.Interface.Finance;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

/// <summary>
/// UI-26, UI-27, UI-29, UI-30, UI-31, UI-32, UI-33, UI-34, FR-SEC-11. Each box reads only what the user may open on its own page (SR-04): the part of a role needs that role, and each
/// box also that this role allows the page it comes from, as widely as the page asks.
/// </summary>
internal sealed class DashboardService(
    ICurrentUser currentUser, IAccessService access, IRepository<UserAccount> accounts, IRepository<NotificationDelivery> deliveries,
    IRepository<Student> students, IReferenceDataService reference, IBackupService backups, IAuditLogService auditLog, INoticeService notices,
    INoticeBoardService noticeBoard, IOfferingTeacherService offeringTeachers, IFinanceReportService financeReports, IMyFeesService myFees,
    IMyRegistrationService myRegistration, IRegistrationService registrations, IMyRoutineService myRoutine, IClassService classes, IAttendanceService attendance, IExcusedAbsenceService excuses,
    IExamEventService examinations, IExamCommitteeService committees, IExamDutyService examDuties, IMyExamEntryService myEntries, IInCourseMarkService marks,
    IMakeUpTestService makeUpTests, IClock clock) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var administrator = currentUser.IsInRole(Roles.SystemAdministrator) ? await GetAdministratorAsync(cancellationToken) : null;
        var published = await noticeBoard.ListAsync(1, cancellationToken);
        return new DashboardDto(administrator, await CountPerDepartmentAsync(cancellationToken), await CountPerBatchAsync(cancellationToken),
            await FindToDoAsync(cancellationToken), [.. published.Items.Take(DashboardDefaults.LatestCount)],
            currentUser.IsInRole(Roles.Student) ? await FindStudentAsync(cancellationToken) : null, await financeReports.FindSummaryAsync(cancellationToken),
            await CountRegistrationsAsync(cancellationToken),
            currentUser.IsInRole(Roles.Student) || currentUser.IsInRole(Roles.Teacher) ? await myRoutine.FindDayAsync(cancellationToken) : null,
            currentUser.IsInRole(Roles.Teacher) ? await classes.FindToRecordAsync(cancellationToken) : null, currentUser.IsInRole(Roles.Mentor) ? await attendance.CountLowAsync(cancellationToken) : null,
            await attendance.CountInDepartmentAsync(cancellationToken), await examinations.FindCurrentAsync(cancellationToken), await FindExamDutiesAsync(cancellationToken));
    }

    /// <summary>The duties of the latest semester that has any; null for a user without a duty.</summary>
    private async Task<IReadOnlyList<MyExamDutyDto>?> FindExamDutiesAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Teacher) && !currentUser.IsInRole(Roles.Examiner) && !currentUser.IsInRole(Roles.Tabulator) && !currentUser.IsInRole(Roles.ExaminationCommitteeMember)
            && !currentUser.IsInRole(Roles.ExaminationCommitteeChairman))
            return null;
        var mine = await examDuties.GetMineAsync(cancellationToken);
        return mine.Count == 0 ? null : [.. mine.Where(d => (d.CalendarYear, d.TermSemesterNo) == (mine[0].CalendarYear, mine[0].TermSemesterNo))];
    }

    /// <summary>UI-27. The student's own ledger and registration only.</summary>
    private async Task<StudentBoxesDto?> FindStudentAsync(CancellationToken cancellationToken)
    {
        if (await myFees.GetAsync(cancellationToken) is not { } ledger)
            return null;
        var registration = await myRegistration.GetAsync(cancellationToken);
        var mine = await attendance.GetMineAsync(null, cancellationToken);
        var maySubmit = registration is { State: "Provisional", CannotSubmit: null, Window: not null };
        return new StudentBoxesDto(ledger.OpenDues.Sum(d => d.ToPay), ledger.Overdue, ledger.OpenDues.Count == 0 ? null : ledger.OpenDues.Min(d => d.DueDate), registration?.State,
            maySubmit ? registration!.Window!.Phase == "Late" ? registration.Window.LateTo : registration.Window.OpenTo : null,
            mine is { Term.IsPresent: true } ? mine.Attendance?.Average : null, mine is { Term.IsPresent: true, Attendance.Average: not null } ? mine.Attendance.Standing : null,
            (await myEntries.GetAsync(cancellationToken)).Where(e => e is { IsSubmitted: false, Problem: null }).Select(e => (DateOnly?)e.LastDay).Min());
    }

    private async Task<RegistrationCountsDto?> CountRegistrationsAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Registrar) || !await ReachesUniversityAsync(Permissions.DashboardView, Roles.Registrar, cancellationToken)
            || !await ReachesUniversityAsync(Permissions.RegistrationView, Roles.Registrar, cancellationToken))
            return null;
        var found = await registrations.SearchAsync(new RegistrationSearchRequest(null), cancellationToken);
        return found.Term is { IsPresent: true } term && found.Counts.Count > 0 ? new RegistrationCountsDto(term, found.Counts) : null;
    }

    /// <summary>UI-31. The admissions come with FR-ADM-16.</summary>
    private async Task<StudentCountsDto?> CountPerDepartmentAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Registrar) || !await ReachesUniversityAsync(Permissions.DashboardView, Roles.Registrar, cancellationToken)
            || !await ReachesUniversityAsync(Permissions.StudentView, Roles.Registrar, cancellationToken))
            return null;

        var counts = await students.Query().GroupBy(s => new { s.Section.Batch.Program.DepartmentId, s.Status })
            .Select(g => new StudentCount(g.Key.DepartmentId, null, g.Key.Status, g.Count())).ToListAsync(cancellationToken);
        var departments = await reference.GetDepartmentsAsync(cancellationToken);
        return ToTable(counts, departments.Select(d => (d.Id, d.Code, (int?)null)));
    }

    /// <summary>UI-30. Results come with FR-EXM-17.</summary>
    private async Task<StudentCountsDto?> CountPerBatchAsync(CancellationToken cancellationToken)
    {
        var own = new HashSet<int>();
        if (currentUser.IsInRole(Roles.DepartmentChairman))
        {
            var dashboard = await access.FindScopeAsync(Permissions.DashboardView, Roles.DepartmentChairman, cancellationToken);
            own.UnionWith((await access.FindScopeAsync(Permissions.StudentView, Roles.DepartmentChairman, cancellationToken)).DepartmentIds.Where(id => dashboard.Covers(id)));
        }
        if (currentUser.IsInRole(Roles.DepartmentCoordinator))
            own.UnionWith((await access.FindScopeAsync(Permissions.StudentView, Roles.DepartmentCoordinator, cancellationToken)).DepartmentIds);
        if (own.Count == 0)
            return null;

        var ids = own.ToList();
        var counts = await students.Query().Where(s => ids.Contains(s.Section.Batch.Program.DepartmentId) && s.Section.Batch.ArchivedAt == null)
            .GroupBy(s => new { s.Section.Batch.Program.DepartmentId, s.Section.Batch.AdmissionYear, s.Status })
            .Select(g => new StudentCount(g.Key.DepartmentId, g.Key.AdmissionYear, g.Key.Status, g.Count())).ToListAsync(cancellationToken);
        var codes = (await reference.GetDepartmentsAsync(cancellationToken)).ToDictionary(d => d.Id, d => d.Code);
        return ToTable(counts, counts.Select(c => (c.DepartmentId, Code: codes.GetValueOrDefault(c.DepartmentId, ""), c.Batch)).Distinct()
            .OrderBy(r => r.Code, StringComparer.Ordinal).ThenByDescending(r => r.Batch));
    }

    private static StudentCountsDto ToTable(List<StudentCount> counts, IEnumerable<(int DepartmentId, string Code, int? Batch)> rows)
    {
        List<StudentStatus> statuses = [.. counts.Select(c => c.Status).Append(StudentStatus.Active).Distinct().Order()];
        return new StudentCountsDto([.. statuses.Select(s => s.ToString())],
            [
                .. rows.Select(r => new StudentCountRowDto(r.DepartmentId, r.Code, r.Batch,
                    [.. statuses.Select(s => counts.Where(c => c.DepartmentId == r.DepartmentId && c.Batch == r.Batch && c.Status == s).Sum(c => c.Count))]))
            ]);
    }

    private async Task<DashboardToDoDto?> FindToDoAsync(CancellationToken cancellationToken)
    {
        var waiting = await notices.ListWaitingAsync(cancellationToken);
        int? gaps = null;
        // STU1, open point 3: the Registrar's office fills in what the old records lack.
        if (currentUser.IsInRole(Roles.Registrar) && await ReachesUniversityAsync(Permissions.StudentEdit, Roles.Registrar, cancellationToken)
            && await ReachesUniversityAsync(Permissions.StudentPersonalDataView, Roles.Registrar, cancellationToken)
            && await ReachesUniversityAsync(Permissions.StudentView, Roles.Registrar, cancellationToken))
            gaps = await students.Query().CountAsync(StudentRecordGaps.Any, cancellationToken);
        var open = await offeringTeachers.FindWithoutTeacherAsync(cancellationToken);
        var absences = currentUser.IsInRole(Roles.DepartmentChairman) ? await excuses.CountWaitingAsync(cancellationToken) : null;
        var unformed = currentUser.IsInRole(Roles.DepartmentChairman) ? await committees.FindMissingAsync(cancellationToken) : null;
        var makeUps = currentUser.IsInRole(Roles.DepartmentChairman) ? await makeUpTests.CountWaitingAsync(cancellationToken) : null;
        var toMark = currentUser.IsInRole(Roles.Teacher) ? await marks.CountMissingAsync(cancellationToken) : null;
        return waiting is null && gaps is null && open is null && absences is null && unformed is null && makeUps is null && toMark is null
            ? null : new DashboardToDoDto(waiting, gaps, open, absences, unformed, makeUps, toMark);
    }

    private async Task<AdministratorDashboardDto> GetAdministratorAsync(CancellationToken cancellationToken)
    {
        var now = clock.Now;
        var today = clock.Today;
        int? activeUsers = null, lockedAccounts = null, failedMessages = null;
        if (await IsAllowedAsync(Permissions.UserView, cancellationToken))
        {
            // The same test as AccountStanding.IsUsable, written so that the database counts.
            activeUsers = await accounts.Query().CountAsync(
                a => a.Status == UserAccountStatus.Active && !(a.ExpiresOn < today), cancellationToken);
            lockedAccounts = await accounts.Query().CountAsync(a => a.LockedUntil > now, cancellationToken);
        }

        if (await IsAllowedAsync(Permissions.JobView, cancellationToken))
        {
            var since = now.AddDays(-DashboardDefaults.FailedMessageDays);
            failedMessages = await deliveries.Query().CountAsync(
                d => d.Status == DeliveryStatus.Failed && d.CreatedAt >= since, cancellationToken);
        }

        BackupSummaryDto? backup = null;
        if (await IsAllowedAsync(Permissions.BackupView, cancellationToken))
        {
            var status = await backups.GetStatusAsync(cancellationToken);
            backup = new BackupSummaryDto(status.IsSetUp, status.LastFull);
        }

        IReadOnlyList<AuditListItemDto>? latestAudit = null;
        if (await IsAllowedAsync(Permissions.AuditView, cancellationToken))
        {
            // "Important" (UI-34): what was changed or exported in the administration of the system, not what was only read.
            var page = await auditLog.SearchAsync(
                new AuditSearchRequest(null, null, ModuleCodes.Administration, null, null, null, 1, ChangesOnly: true), cancellationToken);
            latestAudit = [.. page.Items.Take(DashboardDefaults.LatestCount)];
        }

        return new AdministratorDashboardDto(activeUsers, lockedAccounts, failedMessages, backup, latestAudit);
    }

    /// <summary>
    /// The pages behind these boxes need the whole university (they call RequireForAsync with no department), and the boxes are
    /// the System Administrator's: so that role itself must allow the page university-wide (SR-04). Nothing is refused here.
    /// </summary>
    private Task<bool> IsAllowedAsync(string permission, CancellationToken cancellationToken) =>
        ReachesUniversityAsync(permission, Roles.SystemAdministrator, cancellationToken);

    private async Task<bool> ReachesUniversityAsync(string permission, string role, CancellationToken cancellationToken) =>
        (await access.FindScopeAsync(permission, role, cancellationToken)).IsUniversityWide;

    private sealed record StudentCount(int DepartmentId, int? Batch, StudentStatus Status, int Count);
}
